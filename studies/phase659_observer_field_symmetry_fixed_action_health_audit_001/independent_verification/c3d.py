from an import *
from tf import Rm, reduce
eps = sp.symbols('epsilon')
fi = list(range(16))+[40,41,42]; wi = list(range(16,40))
red = {n: reduce(Ms[n]) for n in ('E','c1','c2','c3','c4')}
ct = sp.symbols('ct1:5')
M = Mtot(E=1, c1=eps)
Mff = M.extract(fi,fi); Mfw = M.extract(fi,wi); Mww = M.extract(wi,wi)
Meff = (Mff - Mfw*Mww.inv()*Mfw.H)
D = Meff - red['E']
eqs=[]
for i in range(19):
    for j in range(19):
        x = sp.expand(sp.cancel(D[i,j]) - sum(ct[n]*red['c%d'%(n+1)][i,j] for n in range(4)))
        if x != 0:
            eqs += [sp.factor(c) for c in sp.Poly(x, w, k).coeffs()]
eqs = list(set(eqs)); print(len(eqs)); [print(e) for e in eqs]
