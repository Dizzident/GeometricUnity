#!/bin/bash
export OMP_NUM_THREADS=1 OPENBLAS_NUM_THREADS=1 MKL_NUM_THREADS=1 PYTHONDONTWRITEBYTECODE=1
cd /tmp/claude-1000/s/072839315055/scratchpad/x671
taskset -c 0-3 python3 m8a_hspec.py T -1 2 > log_m8a.txt 2>&1
for s in 0 1 2 3; do taskset -c 0-3 python3 m8_chain.py 2 $s chain 1/50 > log_m8_chain_2_$s.txt 2>&1 & done; wait
taskset -c 0-3 python3 m8_chain.py 2 0 bisect 1/40 1/10 16 > log_m8_bis_2_0.txt 2>&1 &
taskset -c 0-3 python3 m8_chain.py 2 1 bisect 1/40 1/10 16 > log_m8_bis_2_1.txt 2>&1 &
taskset -c 0-3 python3 m8_chain.py 2 2 bisect 1/50 1/40 20 > log_m8_bis_2_2.txt 2>&1 &
taskset -c 0-3 python3 m8_chain.py 2 3 bisect 1/40 1/10 16 > log_m8_bis_2_3.txt 2>&1 &
wait
