"""Read local Project IV logs and export only performance counters.
No network, no save reads and no paths in the output.
"""
import argparse
from pathlib import Path
import json
import re
import hashlib

def make_report(log):
    digest=hashlib.sha256()
    render=set()
    fg_off=False
    forced_off=False
    version=None
    status=None
    entered=False
    samples=[]
    strict=[]
    geometry=[]
    errors=0
    workers=[]
    last_memory={}
    with log.open("rb") as stream:
        for raw in stream:
            digest.update(raw)
            line=raw.decode("utf-8-sig",errors="replace").strip()
            if line.startswith("Project IV PC "):
                match=re.match(r"Project IV PC (\d+(?:\.\d+){2,3}),",line)
                if match:version=match.group(1)
            if version is None and "Project IV Runtime / NeoTeam PC " in line:
                match=re.search(r"Project IV Runtime / NeoTeam PC (\d+(?:\.\d+){2,3})",line)
                if match:version=match.group(1)
            if "first frame evaluated input=" in line or "feature made render=" in line:
                entered|="first frame evaluated input=" in line
                r=re.search(r"(?:input|render)=(\d+x\d+) output=(\d+x\d+)",line)
                if r:render.add(r.groups())
            if "frame generation off at the start" in line:fg_off=True
            if "frame_generation=off (LARP_FRAME_GENERATION)" in line:forced_off=True
            if re.fullmatch(r"Exit -?\d+",line):status=int(line.split()[1])
            if " ERROR " in line:errors+=1
            if "IV " not in line and "IV30 scene" not in line and "deferred lists (auto)" not in line:continue
            fields={k:int(v) for k,v in re.findall(r"\b([a-z0-9_]+)=(\d+)(?=\s|$)",line)}
            if "IV gameplay frames=" in line:
                keys="frames elapsed_us draws within_33ms over_50ms max_us".split()
                if all(k in fields for k in keys) and fields["frames"]>0 and fields["elapsed_us"]>0:
                    samples.append({k:fields[k] for k in keys})
            elif "IV30 scene valid=true foreground=true" in line:
                fps=re.search(r"base_fps=(\d+(?:\.\d+)?)",line)
                if fps and float(fps.group(1))>0 and fields.get("frames",0)>0:
                    row={k:fields[k] for k in "frames draws within_33ms over_50ms max_us pacing_us vram_mib budget_mib".split() if k in fields}
                    row["elapsed_us"]=int(round(row["frames"]*1e6/float(fps.group(1))))
                    strict.append(row)
            elif entered and "IV geometry: live pages" in line and fields.get("live_mb",0)>0 and "old_rounding_mb" in fields:
                geometry.append([fields["live_mb"],fields["old_rounding_mb"]])
            elif "IV memory: GPU buffers" in line:
                last_memory={k:fields[k] for k in ("sparse_refused","released_early_mb","ahead_requests") if k in fields}
            elif "deferred lists (auto)" in line and "pairs" in fields:
                workers.append(dict(pairs=fields["pairs"],deferred="ours=true" in line))
    def summary(w):
        if not w:return None
        def total(key):return sum(r.get(key,0) for r in w)
        n=total("frames")
        us=total("elapsed_us")
        return {"windows":len(w),"frames":n,"seconds":round(us/1e6,3),"fps":round(1e6*n/us,2),
                "within_33ms_pct":round(total("within_33ms")*100/n,2),"over_50ms":total("over_50ms"),
                "max_ms":max(r.get("max_us",0) for r in w)/1000}
    steady=[r for r in strict if r.get("pacing_us",0)<=5000]
    return {"build":version,"log_sha256":digest.hexdigest(),"exit":status,"errors":errors,
            "render_pairs":sorted(render),"native_1080_fg_off_at_start":render=={("1920x1080","1920x1080")} and fg_off and forced_off,
            "all_counted_foreground_frames":summary(samples),
            "legacy_clean_windows":summary(steady),
            "legacy_all_valid_windows":summary(strict),
            "legacy_over_budget_windows":sum(r.get("vram_mib",0)>r.get("budget_mib",0)>0 for r in steady),
            "geometry_mib_live_and_reference":geometry,"counters":last_memory,"worker_trials":workers,
            "frame_groups":samples,"legacy_windows":strict}

if __name__=="__main__":
    p=argparse.ArgumentParser()
    p.add_argument("log",type=Path)
    p.add_argument("out",type=Path)
    args=p.parse_args()
    result=make_report(args.log)
    if not result["build"]:p.error("Unknown log format")
    if args.out.exists():p.error("Output already exists. Choose a new name.")
    with args.out.open("x",encoding="utf-8") as file:
        json.dump(result,file,indent=2)
    print(result["all_counted_foreground_frames"] or result["legacy_clean_windows"] or "No gameplay samples")

