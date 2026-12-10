# NOTE: the "sign-sum = signature(dK/dE)" shortcut tried in d4_inertia.py is INVALID for constrained pencils (the standard
# healthy massive vector-spinor has an indefinite dK/dE); kept as a recorded failure. Direct exact scan instead.
from d4_c1c2 import *
from multiprocessing import Pool
import itertools, sys
c2s,c4s=sp.symbols('c2 c4',real=True)
def gram_tau():
    S=M1(c2s,c4s,1,0,0,4,1); Km=S.blocks()[R(1,2)].subs(k,3); A=Km.diff(E)
    ns=Km.subs(E,-3).nullspace(); Nn=Matrix.hstack(*ns); Gm=(Nn.H*A*Nn).applyfunc(sp.simplify)
    return len(ns),sp.factor(Gm.det()),Gm.applyfunc(sp.factor)
def pt(a):
    c2v,c4v,n2v,n3v=a
    c=content(M1(c2v,c4v,1,n2v,n3v,4,1))
    return (a,c['healthy'],c['massive'],c['massless'],c['other'],[d[3] for d in c['desc'] if d[0]=='1/2'])
if __name__=="__main__":
    n,dg,Gm=gram_tau(); print("massless kernel dim",n,"; det Gram (c2,c4 general, nu decoupled) =",dg); print("   Gram =",Gm)
    vals=[-3,-1,-R(1,3),0,R(1,7),R(1,2),1,2,4]
    pts=[(a,b,0,0) for a,b in itertools.product(vals,vals)]
    import random; random.seed(665)
    q=lambda: R(random.randint(-12,12),4)
    pts+=[(q(),q(),q(),q()) for _ in range(40)]
    with Pool(4) as p: res=p.map(pt,pts,chunksize=4)
    good=[r for r in res if r[1]]
    print(f"scan of the 14D-covariant shift family: {len(res)} points (81 grid with nu decoupled + 40 random with nu couplings); healthy: {len(good)}")
    for r in good: print("  HEALTHY",r)
    # classification of failure modes
    from collections import Counter
    def mode(r):
        signs=[x[4] for x in r[5][0]]; ml=[x[4] for x in r[5][0] if x[1]=='0']
        return ("massless:"+",".join(ml), "others:"+",".join(sorted(set(x[4] for x in r[5][0] if x[1]!='0'))))
    for m,cnt in Counter(mode(r) for r in res).most_common(): print("  ",cnt,m)
