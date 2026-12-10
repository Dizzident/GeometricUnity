from an import *
from tf import Rm, reduce
R = sp.Rational
eps = sp.symbols('epsilon')
fi = list(range(16))+[40,41,42]; wi = list(range(16,40))
for m in (2,1,0):
    B = block(Mtot(E=1,c1=eps), m)
    num = {eps:R(1,3), w:R(7,5), k:1}
    r = B.subs(num).rank(); S = pick_minor(B,num,r)
    d = ddet(B.extract(S,S).subs(k,1))
    print('direct m',m,'rank',r,'det',d, ' W roots', sp.solve(sp.numer(sp.together(d)).subs(w,sp.sqrt(W)),W))
M = Mtot(E=1, c1=R(1,3))
Mff = M.extract(fi,fi); Mfw = M.extract(fi,wi); Mww = M.extract(wi,wi)
print('Mww rank', Mww.rank())
Meff = (Mff - Mfw*Mww.inv()*Mfw.H).applyfunc(sp.expand)
red = {n: reduce(Ms[n]) for n in ('E','c1','c2','c3','c4')}
ct = sp.symbols('ct1:5')
D = Meff - red['E']
eqs=[]
for i in range(19):
    for j in range(19):
        x = sp.expand(D[i,j] - sum(ct[n]*red['c%d'%(n+1)][i,j] for n in range(4)))
        if x != 0:
            eqs += sp.Poly(x, w, k).coeffs()
eqs = list(set(eqs)); print(len(eqs), eqs[:12])
print(sp.solve(eqs, ct, dict=True))
