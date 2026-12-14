#!/bin/bash
# usage: runmem.sh out err cmd...   ; records peak RSS via python resource of children
out=$1; err=$2; shift 2
python3 - "$out" "$err" "$@" <<'PY'
import sys,subprocess,resource,time
out,err=sys.argv[1],sys.argv[2]; cmd=sys.argv[3:]
t=time.time()
r=subprocess.run(["taskset","-c","0-3"]+cmd,stdout=open(out,"w"),stderr=open(err,"w"))
ru=resource.getrusage(resource.RUSAGE_CHILDREN)
open(err,"a").write("\nEXIT %d WALL %.1fs CPU %.1fs PEAKRSS %.0f MB\n"%(r.returncode,time.time()-t,ru.ru_utime+ru.ru_stime,ru.ru_maxrss/1024))
PY
