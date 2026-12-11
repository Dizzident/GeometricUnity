#!/bin/bash
export OMP_NUM_THREADS=1 OPENBLAS_NUM_THREADS=1 MKL_NUM_THREADS=1 PYTHONDONTWRITEBYTECODE=1
cd /tmp/claude-1000/s/072839315055/scratchpad/x671
for s in 0 1 2 3; do taskset -c 0-3 python3 m4_struct.py T -1 2 $s > log_m4_T_-1_2_$s.txt 2>&1 & done; wait
