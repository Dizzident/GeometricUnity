from model import *
import numpy as np
from run4 import residue
B=-(C0@g5)
def word(al,be,s,side='R'):
    P=I8+s*Om
    Bm=np.zeros((56,56),dtype=np.int64)
    for c in range(6):
        w=(al if c<4 else be)
        Bm[:8,8+8*c:16+8*c]=w*(Ca@Gu[c]@P)
    return asym(Bm)
for kap in (1,2,3):
    S=kinetic(B,-1,kap)
    for (al,be) in ((1,0),(0,1),(1,1),(1,2),(1,3),(2,1),(1,-1),(1,-2)):
        A=word(al,be,1)
        r=massless(S,A)
        print("kappa",kap,"(alpha,beta)",(al,be),"null",r['null'],"gauge",r['gauge'],"massless",sum(r['table'].values()),"residue(+,0,-)",tuple(int(x) for x in residue(S,A)),"index",index(r['table']) or 0,flush=True)
