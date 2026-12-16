from fractions import Fraction as Fr
from functools import lru_cache
from collections import Counter
from itertools import product

def dimU(lam):
    n=len(lam); num=1; den=1
    for i in range(n):
        for j in range(i+1,n):
            num*= (lam[i]-lam[j]+j-i); den*=(j-i)
    return num//den

def CU(lam):
    n=len(lam)
    return sum(l*(l+n+1-2*(i+1)) for i,l in enumerate(lam))

def E(lam, x):
    """E*L for U(n) irrep lam; x = lam_param/(1-n*lam_param). metric L[tr h^2 - lam (tr h)^2]."""
    s=sum(lam)
    return Fr(CU(lam),4)+Fr(s*s,4)*x

def E_su(lam):
    n=len(lam); s=sum(lam)
    return Fr(CU(lam),4)-Fr(s*s,4*n)

def xof(lamp,n=4):
    lamp=Fr(lamp); return lamp/(1-n*lamp)

@lru_cache(maxsize=None)
def _w(lam):
    n=len(lam)
    if n==1: return ((lam,1),)
    out=Counter()
    ranges=[range(lam[i+1],lam[i]+1) for i in range(n-1)]
    for nu in product(*ranges):
        last=sum(lam)-sum(nu)
        for w,m in _w(tuple(nu)):
            out[w+(last,)]+=m
    return tuple(out.items())

def weights(lam):
    """weight multiset of U(n) irrep, entries may be negative."""
    sh=min(lam); l0=tuple(l-sh for l in lam)
    return {tuple(a+sh for a in w):m for w,m in _w(l0)}

def dominant(n,lo,hi):
    def rec(pre):
        if len(pre)==n: yield tuple(pre); return
        top=hi if not pre else pre[-1]
        for v in range(top,lo-1,-1):
            yield from rec(pre+[v])
    yield from rec([])
