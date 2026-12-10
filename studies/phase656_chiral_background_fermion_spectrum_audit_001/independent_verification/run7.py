from model import *
import numpy as np
from run4 import residue
from run6 import word
B=-(C0@g5)
for kap,al,be in ((4,1,2),(9,1,3),(2,1,2),(8,1,2),(4,1,1),(4,2,4),(4,1,-2)):
    S=kinetic(B,-1,kap); A=word(al,be,1); r=massless(S,A)
    print("kappa",kap,"(alpha,beta)",(al,be),"null",r['null'],"gauge",r['gauge'],"residue(+,0,-)",tuple(int(x) for x in residue(S,A)),"index",index(r['table']) or 0,flush=True)
