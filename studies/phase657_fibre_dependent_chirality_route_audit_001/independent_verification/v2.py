from fractions import Fraction as F
from itertools import product, combinations_with_replacement
from collections import Counter
h=F(1,2)
vec=[(h,h),(h,-h),(-h,h),(-h,-h)]            # (1/2,1/2) of sl2 x sl2 = complexified so(1,3)
sym2=Counter()
for u,v in combinations_with_replacement(range(4),2):
    sym2[(vec[u][0]+vec[v][0],vec[u][1]+vec[v][1])]+=1
print("Sym2 weights:",dict(sym2))
def pos_half(ws):
    # choose one of each +- pair (zero weights come in pairs: count/2 zeros)
    c=Counter(ws); out=[]
    for w,m in c.items():
        if w==(0,0): out+= [w]*(m//2)
        elif w>(0,0): out+=[w]*m
    return out
def spinor(pairs):
    S={0:Counter(),1:Counter()}
    for signs in product([1,-1],repeat=len(pairs)):
        w=(sum(s*p[0] for s,p in zip(signs,pairs))/2, sum(s*p[1] for s,p in zip(signs,pairs))/2)
        S[sum(1 for s in signs if s<0)%2][w]+=1
    return S
def decompose(ch):
    ch=Counter(ch); res=Counter()
    while sum(ch.values())>0:
        w=max(k for k,v in ch.items() if v>0)   # lexicographic highest
        j1,j2=w; m=ch[w]; res[(j1,j2)]+=m
        a=-j1
        while a<=j1:
            b=-j2
            while b<=j2:
                ch[(a,b)]-=m; b+=1
            a+=1
        assert all(v>=0 for v in ch.values())
    return dict(res)
q=pos_half(list(sym2.elements()))
Sq=spinor(q)
print("S+(q) under so(1,3):",decompose(Sq[0])); print("S-(q):",decompose(Sq[1]))
V=pos_half(vec)
SX=spinor(V); print("S(X) halves:",decompose(SX[0]),decompose(SX[1]))
S14=spinor(V+q)
for c in (0,1):
    d=decompose(S14[c]); print("14D half",c,"dim",sum(S14[c].values()),":",d,"| trivial (0,0) multiplicity:",d.get((F(0),F(0)),0))
# boost weight = a-b (real), rotation = a+b: spinor boost weights
print("boost weights on S(q):",sorted(Counter(a-b for (a,b),m in (Sq[0]+Sq[1]).items() for _ in range(m)).items()))
# symmetric/antisymmetric square of 64 of Spin(14): dims
from math import comb
print("Sym2(64)=",64*65//2,"=L3+L7/2:",comb(14,3)+comb(14,7)//2,"; Alt2(64)=",64*63//2,"=L1+L5:",14+comb(14,5))
