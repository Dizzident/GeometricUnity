import time, numpy as np
from sym import *
from cl import Cl
ps = pick_primes(); print("primes", ps, [sqrt_m1(p) for p in ps])
# small sanity n=4 signature (1,3): compare with dense
for q in ([1,-1,-1,-1],):
    cl = Cl(q); p=[1,0,0,0]
    m = build_LR(cl,p)
    for name,M in (("L+R",m['L']+m['R']),("L-R",m['L']-m['R']),("L",m['L'])):
        d = M.toarray()
        print(name, "dense float rank", np.linalg.matrix_rank(d.astype(float)), "exact", exact_rank(d.tolist()))
    comps = components(list(m.values()))
    print("ncomps", len(comps), set((len(r),len(c)) for r,c in comps))
t=time.time()
cl = Cl([1]*7+[-1]*7); p=[1]+[0]*13
m = build_LR(cl,p); print("build", time.time()-t)
comps = components([m['L'],m['R']]); print("comps", len(comps), set((len(r),len(c)) for r,c in comps), time.time()-t)
BL = extract_blocks(m['L'],comps); BR = extract_blocks(m['R'],comps); print("extract", time.time()-t)
for name,B in (("E3A",BL+BR),("E3C",BL-BR),("L",BL)):
    r1 = batch_rank_mod(B, ps[0]).sum(); r2 = batch_rank_mod(B, ps[1]).sum()
    print(name, r1, r2, time.time()-t)
u = set(B.tobytes() for B in (BL+BR)); print("unique E3A blocks", len(u))
