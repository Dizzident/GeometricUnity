#!/bin/bash
# usage: runq.sh N cmdfile   -- run the commands of cmdfile (one per line) with at most N at a time, single-threaded each
export OMP_NUM_THREADS=1 OPENBLAS_NUM_THREADS=1 MKL_NUM_THREADS=1 PYTHONDONTWRITEBYTECODE=1
cd /tmp/claude-1000/s/072839315055/scratchpad/x668
N=$1; f=$2
xargs -P $N -I{} sh -c '{}' < $f
