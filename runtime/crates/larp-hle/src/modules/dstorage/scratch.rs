//! Worker-local source buffers. A slot never holds a game pointer or borrowed
//! data. Retain the initialized length, even after a shorter request, so that
//! reusing the buffer does not zero the high-water mark over and over.
use std::cell::RefCell;
use std::ops::{Deref, DerefMut};
use std::sync::atomic::{AtomicU64, Ordering::Relaxed};

const LIMIT: usize = 2 << 20;
thread_local! {
    static CACHE: RefCell<[Vec<u8>; 2]> = const { RefCell::new([Vec::new(),Vec::new()]) };
}
static CALLS: AtomicU64 = AtomicU64::new(0);
static REUSED: AtomicU64 = AtomicU64::new(0);
static SAVED: AtomicU64 = AtomicU64::new(0);

#[derive(Clone, Copy)]
pub(super) enum Stage {
    File,
    Packed,
}

pub(super) struct Buffer {
    data: Vec<u8>,
    len: usize,
    stage: Stage,
}

impl Buffer {
    pub(super) fn take(stage: Stage, len: usize) -> Self {
        // Leave the cached entry alone for large one-off loads. No borrow
        // survives a read, an inflate, or a nested request on the same thread.
        let mut data = if len <= LIMIT {
            CACHE.with(|c| std::mem::take(&mut c.borrow_mut()[stage as usize]))
        } else {
            Vec::new()
        };
        if data.len() < len {
            data.reserve_exact(len - data.len());
            data.resize(len, 0);
        } else if len != 0 {
            REUSED.fetch_add(1, Relaxed);
            SAVED.fetch_add(len as u64, Relaxed);
        }
        let requests = CALLS.fetch_add(1, Relaxed) + 1;
        if requests.is_multiple_of(8192) {
            tracing::info!(
                requests,
                hits = REUSED.load(Relaxed),
                reused_mib = SAVED.load(Relaxed) >> 20,
                "IV stream: source buffer reuse"
            );
        }
        Self { data, len, stage }
    }

    pub(super) fn truncate(&mut self, len: usize) {
        self.len = self.len.min(len);
    }
}
impl Deref for Buffer {
    type Target = [u8];
    fn deref(&self) -> &[u8] {
        &self.data[..self.len]
    }
}
impl DerefMut for Buffer {
    fn deref_mut(&mut self) -> &mut [u8] {
        &mut self.data[..self.len]
    }
}
impl Drop for Buffer {
    fn drop(&mut self) {
        if self.data.capacity() <= LIMIT {
            let _ = CACHE.try_with(|c| {
                let mut slots = c.borrow_mut();
                let slot = &mut slots[self.stage as usize];
                if slot.len() < self.data.len() {
                    *slot = std::mem::take(&mut self.data);
                }
            });
        }
    }
}

/// A file buffer is exposed only after read_into filled it in full.
/// For a compressed intermediate, expose exactly the returned byte count.
pub(super) enum Source<'a> {
    Memory(&'a [u8]),
    Filled(Buffer),
}
impl Deref for Source<'_> {
    type Target = [u8];
    fn deref(&self) -> &[u8] {
        match self {
            Self::Memory(b) => b,
            Self::Filled(b) => b,
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn iv30_source_short_read_and_nested_request_keep_disjoint_storage() {
        let mut src = Buffer::take(Stage::File, 8192);
        src.fill(0x74);
        let mut nested = Buffer::take(Stage::File, 64);
        nested.fill(2);
        let mut packed = Buffer::take(Stage::Packed, 8192);
        packed[..5].copy_from_slice(b"ready");
        packed.truncate(5);
        assert!(src.iter().all(|&b| b == 0x74));
        assert_eq!(&*Source::Filled(packed), b"ready");
        let p = src.as_ptr();
        drop(nested);
        drop(src);
        let mut next = Buffer::take(Stage::File, 4);
        assert_eq!(next.as_ptr(), p);
        next.copy_from_slice(b"full");
        assert_eq!(&*Source::Filled(next), b"full");
        assert_eq!(Buffer::take(Stage::File, 8192).as_ptr(), p);
    }
    #[test]
    fn iv30_source_oversize_and_zero_sized_request_do_not_discard_cache() {
        let src = Buffer::take(Stage::File, 16384);
        let p = src.as_ptr();
        drop(src);
        drop(Buffer::take(Stage::File, LIMIT + 17));
        assert!(Buffer::take(Stage::File, 0).is_empty());
        assert_eq!(Buffer::take(Stage::File, 16384).as_ptr(), p);
        let val = [1, 2, 3];
        assert_eq!(Source::Memory(&val).as_ptr(), val.as_ptr());
    }
}
