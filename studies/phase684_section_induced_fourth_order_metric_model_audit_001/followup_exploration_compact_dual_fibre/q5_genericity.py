# Q5: same computation for U(n)/O(n), n=2..6. Zero-charge sector: E L = C_U(2mu)/4, sum mu=0.
from fractions import Fraction as Fr
from collections import defaultdict
from lib import *
import sympy as sp
for n in [2,3,4,5,6]:
    B={2:8,3:6,4:5,5:4,6:4}[n]
    d=defaultdict(list)
    for mu in dominant(n,-B,B):
        if sum(mu)==0: d[Fr(CU(tuple(2*m for m in mu)),4)].append(mu)
    vals=sorted(d)[:9]
    print(f"n={n}: Einstein const of SU(n)/SO(n) = n/4 = {Fr(n,4)} /L; zero-charge E L:",[str(v) for v in vals])
    print("      multiplicities:",[sum(dimU(tuple(2*m for m in mu)) for mu in d[v]) for v in vals])
    print("      ratios to first nonzero:",[str(v/vals[1]) for v in vals[1:]])
    # charged lowest mode Sym^2: E L=(n+1)/2 + lam/(1-n lam)
print("\ngeneral n [hand, checked above]: lowest zero-charge mode mu=(1,0..0,-1): E L = n+1 (dim of V_(2,0..0,-2));")
print("   next for n>=4: mu=(1,1,0..0,-1,-1): E L = 2n ; ratio 2n/(n+1): n=4 -> 8/5, n=5 -> 5/3, n=6 -> 12/7.")
print("   n=2: E L = k(2k+1) = l(l+1)/2 with l=2k: the even-l modes of a round 2-sphere of radius^2 2L, i.e. RP^2.")
n,lam=sp.symbols('n lam')
print("   lowest charged scalar (function S_ij): E L = (n+1)/2 + lam/(1-n lam); pure circle det(S)^k: E L = n k^2/(1-n lam).")
