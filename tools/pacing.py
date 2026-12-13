"""Approximate five-second frame-pacing statistics from a local developer log."""
from pathlib import Path
import sys
import re
import json

from statistics import median
import datetime
def number(x):
 return datetime.datetime.fromisoformat(x.split('Z')[0]).timestamp()
def pacing(p):
 log=p.read_text('utf-8-sig')
 data=[];prev=None;zones=[]
 for i in log.splitlines():
  if "IV gameplay " in i:
   end=number(i)
   sec=int(re.search(r'elapsed_us=(\d+)',i).group(1))/1e6
   if sec>0:zones.append((end-sec,end))
  if "times between presents over" in i:prev=[number(i),*[float(v) for v in re.findall(r'[\d]+\.[\d]+',i.split("frames:",1)[1])]]
  if prev and " draws/frame;" in i and "ms/frame" in i and 'fps,' in i:
   match=re.search(r' ([0-9.]+) fps, .+\), ([0-9]+) draws/frame;',i)
   if match and len(prev)==9:
    f,draws=map(float,match.groups())
    if draws>=3000 and not(abs(prev[2]-66.67)<1.0 or prev[1]<10):data.append([int(draws),f,*prev])
    prev=None
 both=[]
 for r in data:
  when=r[2]
  cov=sum(max(0,min(end,when)-max(begin,when-5)) for begin,end in zones)
  if cov>=4:both.append([r[0],r[1],*r[3:]])
 return both
def report(data):
 print("min_draws windows draws FPS p50_ms p95_ms delta_p50_ms delta_p95_ms longest_ms")
 for bounds in [(3000,6000),(6000,8000),(8000,20000)]:
  q=[v for v in data if bounds[0]<=v[0]<bounds[1]]
  if q:print(bounds[0],len(q),*[round(median(w[i] for w in q),2) for i in (0,1,3,4,7,8)],round(max(w[6] for w in q),1))

if __name__=="__main__":
 for source in sys.argv[1:]: report(pacing(Path(source)))

