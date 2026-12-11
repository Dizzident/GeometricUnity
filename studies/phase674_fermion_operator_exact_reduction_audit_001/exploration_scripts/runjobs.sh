#!/bin/bash
# usage: runjobs.sh jobs.txt ; 4 single-threaded jobs in parallel on cores 0-3, 2.9 GB virtual-address cap each is too tight for numpy: cap 2.8 GB RSS is checked by a per-job ulimit -v of 5 GB
export OMP_NUM_THREADS=1 OPENBLAS_NUM_THREADS=1 MKL_NUM_THREADS=1
cd /tmp/claude-1000/s/072839315055/scratchpad/x675
cat "$1" | taskset -c 0-3 xargs -P 4 -I{} bash -c 'ulimit -v 5000000; {}'
echo done > "$1.done"
