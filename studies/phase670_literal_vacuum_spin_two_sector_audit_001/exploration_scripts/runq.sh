#!/bin/bash
# usage: runq.sh N cmdfile -- at most N single-threaded commands at a time, all pinned to cores 0-3
export OMP_NUM_THREADS=1 OPENBLAS_NUM_THREADS=1 MKL_NUM_THREADS=1 PYTHONDONTWRITEBYTECODE=1
cd /tmp/claude-1000/s/072839315055/scratchpad/x671
xargs -P $1 -I{} sh -c 'taskset -c 0-3 {}' < $2
