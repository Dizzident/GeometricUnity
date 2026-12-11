# Port side check (phase673), FLOAT, not run by the study program, enters no check.
# Purpose: an independent look at the one result found only by the port (check E3): for eps_C = -1 the cofactor of the
# plain-link determinant meets each shell at one further value of the invariants. This script uses the VERIFIER's gamma
# construction (independent_verification/cl.py), not the port's, and floating-point eigenvalues of sigma^-1 M.
# Run from the study folder:  taskset -c 0-3 python3 port_side_check_extra_locus.py     (about 4 minutes, 4 threads)
# Printed result of the run of 2026-12-11:
#   exceptional direction for the 210-shell epsC -1 p.p 0.07492 roots within 0.1% of 198^2: 384  of 210^2: 1024
#   exceptional direction for the 210-shell epsC 1 p.p 0.07492 roots within 0.1% of 198^2: 384  of 210^2: 896
#   exceptional direction for the 198-shell epsC -1 p.p 0.095135 roots within 0.1% of 198^2: 512  of 210^2: 896
#   exceptional direction for the 198-shell epsC 1 p.p 0.095135 roots within 0.1% of 198^2: 384  of 210^2: 896
#   generic mixed direction e0 + S01/2 epsC -1 p.p 0.75 roots within 0.1% of 198^2: 384  of 210^2: 896
#   generic mixed direction e0 + S01/2 epsC 1 p.p 0.75 roots within 0.1% of 198^2: 384  of 210^2: 896
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "independent_verification"))
import numpy as np
from cl import *
g,Om=gens()
def count(P,epsC,label):
    S=sigma(g,np.zeros(14,dtype=int)).astype(float)*0
    # build sigma with float momentum: linear in P
    for a in range(14):
        if P[a]!=0:
            e=np.zeros(14,dtype=int); e[a]=1
            S+=P[a]*sigma(g,e).astype(float)
    M=Mop(g,T_plain(g,TAU),epsC).astype(float)
    n=np.linalg.eigvals(np.linalg.solve(S,M))
    pp=float((ETA*P*P).sum()); z=n*n*pp
    c210=int((abs(z-210**2)<1e-3*210**2).sum()); c198=int((abs(z-198**2)<1e-3*198**2).sum())
    print(label,"epsC",epsC,"p.p",round(pp,6),"roots within 0.1% of 198^2:",c198," of 210^2:",c210,flush=True)
# on the 210-shell: a : b = 2174684625 : -1871541225 ; realise with e0 (a>0) and S01 (b<0)
P=np.zeros(14); P[0]=np.sqrt(2174684625.0); P[4]=np.sqrt(1871541225.0); P/=np.linalg.norm(P)
for e in (-1,1): count(P,e,"exceptional direction for the 210-shell")
# on the 198-shell: a : b = -8862327133 : 10725850069 ; realise with e1 (a<0) and S12 (b>0)
P=np.zeros(14); P[1]=np.sqrt(8862327133.0); P[7]=np.sqrt(10725850069.0); P/=np.linalg.norm(P)
for e in (-1,1): count(P,e,"exceptional direction for the 198-shell")
P=np.zeros(14); P[0]=1.0; P[4]=0.5
for e in (-1,1): count(P,e,"generic mixed direction e0 + S01/2")
