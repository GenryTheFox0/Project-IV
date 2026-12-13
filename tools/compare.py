"""Compare runs inside matching draw-count bands. Requires Python 3."""
import json
import sys
from pathlib import Path

import collections

def blocks(s,spacing):
 buckets=collections.defaultdict(list)
 for r in s['frame_groups']:
  if r['elapsed_us']>=2_000_000:buckets[r['draws']//spacing].append(r)
 return buckets
def comparable(first,last,spacing=500):
 a,b=blocks(first,spacing),blocks(last,spacing)
 records=[]
 for band in sorted(set(a)&set(b)):
  def one(arr):
   pts=sum(r['frames'] for r in arr)
   return dict(frames=pts, seconds=sum(r['elapsed_us'] for r in arr)*1e-6,
    slow=sum(r['over_50ms'] for r in arr),good=sum(r['within_33ms'] for r in arr))
  if min(len(a[band]),len(b[band]))<2:continue
  left,right=one(a[band]),one(b[band])
  records.append((band*spacing,min(left['frames'],right['frames']),left,right))
 def side(i,ls):
  n=sum(row[1] for row in ls)
  if not n:return None
  def avg(field):return sum(r[1]*r[i][field]/r[i]['frames'] for r in ls)/n
  return {'fps':round(1/avg('seconds'),2),'over50':round(100*avg('slow'),1),'to33':round(100*avg('good'),1)}
 def summary(lines):
  return dict(overlap_frames=sum(r[1] for r in lines),band_count=len(lines),earlier=side(2,lines),later=side(3,lines))
 print('common',spacing,summary(records),'busy',summary([r for r in records if r[0]>=8000]))
 return {'bands':records,'total':summary(records),'busy':summary([r for r in records if r[0]>=8000])}

if __name__=="__main__":
 if len(sys.argv)!=3:raise SystemExit("Pass two experiment JSON files, earlier then later")
 a,b=[json.loads(Path(i).read_text('utf-8')) for i in sys.argv[1:]]
 for width in (500,1000,2000):
  comparable(a,b,width)

