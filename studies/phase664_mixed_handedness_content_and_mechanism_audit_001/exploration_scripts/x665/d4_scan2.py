# Targeted exact scan in the only region where health is possible for the 14D-covariant shift family:
# massless Gram B/25 > 0 and extra pole non-tachyonic (B/A > 0) => A > 0, B > 0.   Also complex c2 and nu couplings.
from d4_c1c2 import *
from multiprocessing import Pool
import random
def pt(a):
    c2v,c4v,n2v,n3v=a
    c=content(M1(c2v,c4v,1,n2v,n3v,4,1))
    h=[d[3] for d in c['desc'] if d[0]=='1/2'][0]
    return (a,c['healthy'],tuple(sorted(set((x[1]=='0',x[4]) for x in h))))
if __name__=="__main__":
    random.seed(6650); pts=[]
    q=lambda lo,hi,den=6: R(random.randint(lo*den,hi*den),den)
    while len(pts)<160:
        c2v=q(-4,4); c4v=q(-4,6); A=39*c2v**2-6*c2v+36*c4v+3; B=7*c2v+49*c4v+3
        if A>0 and B>0: pts.append((c2v,c4v,0,0))
    for _ in range(40): pts.append((q(-2,2)+I*q(-2,2),q(-2,4),0,0))
    for _ in range(40): pts.append((q(-2,2)+I*q(-2,2),q(-2,4),q(-2,2)+I*q(-1,1),q(-2,2)+I*q(-1,1)))
    with Pool(4) as p: res=p.map(pt,pts,chunksize=4)
    from collections import Counter
    for nm,sl in (("real c2, A>0,B>0, nu decoupled",res[:160]),("complex c2, nu decoupled",res[160:200]),("complex c2, complex nu couplings",res[200:])):
        print(f"{nm}: {len(sl)} points, healthy {sum(1 for r in sl if r[1])}")
        for m,cnt in Counter(r[2] for r in sl).most_common(): print("    ",cnt,[("massless" if a else "massive")+":"+s for a,s in m])
        for r in sl:
            if r[1]: print("   HEALTHY",r)
