from an import *
from tf import Rm, reduce
R = sp.Rational
eps = sp.symbols('epsilon', real=True)
fi = list(range(16))+[40,41,42]; wi = list(range(16,40))
red = {n: reduce(Ms[n]) for n in ('E','c1','c2','c3','c4')}
ct = sp.symbols('ct1:5')
def eff_c(M):
    Mff = M.extract(fi,fi); Mfw = M.extract(fi,wi); Mww = M.extract(wi,wi)
    Meff = (Mff - Mfw*Mww.inv()*Mfw.H)
    D = Meff - red['E']
    eqs=[]
    for i in range(19):
        for j in range(19):
            x = sp.expand(sp.cancel(D[i,j]) - sum(ct[n]*red['c%d'%(n+1)][i,j] for n in range(4)))
            if x != 0:
                eqs += [sp.cancel(c) for c in sp.Poly(x, w, k).coeffs()]
    eqs = list(set(eqs))
    return sp.solve(eqs, ct, dict=True), Meff
sol, Meff = eff_c(Mtot(E=1, c1=eps))
print(sol)
s = {c: sp.factor(v) for c,v in sol[0].items()}; print(s)
c1e,c2e,c3e,c4e = [s[c] for c in ct]
chk = (Meff - (red['E'] + c1e*red['c1']+c2e*red['c2']+c3e*red['c3']+c4e*red['c4'])).applyfunc(sp.cancel)
print('exact off-shell equality of 19x19 forms (symbolic eps):', chk.is_zero_matrix)
c13=c1e+c3e; c14=c1e+c4e; c123=c1e+c2e+c3e
print('c13',sp.factor(c13),'c14',sp.factor(c14),'c123',sp.factor(c123), 'c2',sp.factor(c2e))
print('s2 =', sp.factor(1/(1-c13)), ' s1 =', sp.factor((2*c1e-c1e**2+c3e**2)/(2*c14*(1-c13))), ' s0 =', sp.factor(c123*(2-c14)/(c14*(1-c13)*(2+c13+3*c2e))))
print('series', [sp.series(x,eps,0,4) for x in (c1e,c2e,c3e,c4e)])
# generic c's with independent connection, numeric sample
num = {c1:R(1,3),c2:R(1,7),c3:R(2,11),c4:R(1,13)}
sol2,_ = eff_c(Mtot(E=1,c1=c1,c2=c2,c3=c3,c4=c4).subs(num)); print('generic sample:', sol2)
for ev in (R(1,4),R(1,2),2,R(-1,4)):
    Mn = Mtot(E=1,c1=ev)
    print('eps',ev,'residues (null,pos,neg) at s2,s1,s0:',[residue_inertia(Mn,{k:1},float(sp.sqrt(s_))) for s_ in (1+ev,1+ev/2,1)])
