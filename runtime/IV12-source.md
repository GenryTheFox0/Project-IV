# Project IV Runtime 0.6.3.12

Backports from skuza-oss/vodka 0.7.0 (ad61e45734ef790fe2de3f16e425eb566e48fc2d), GPL-3.0-or-later.

* heapfeed.rs and queue.rs use the 0.7.0 implementation. The intent is to batch overlapping CPU writes without changing their order and to preserve dependency ordering on a queue's first wait.
* draw.rs uses the 0.7.0 descriptor slot masks, compact access lists, retained snapshots and bind record walk with corresponding tests. The host PSO interface, hardware tracing, image outputs, indirect dispatch and shader translation ABI remain on the existing Project IV path.
* Launcher worker comparisons are opt-in. The last nine valid trials on the test PC all selected deferred translation.

These changes require in-world measurement.
