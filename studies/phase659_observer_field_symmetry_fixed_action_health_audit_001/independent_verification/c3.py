from an import *
from tf import Rm, reduce
R = sp.Rational
eps = sp.symbols('epsilon')
fi = list(range(16))+[40,41,42]; wi = list(range(16,40))
def effective(M):
    Mff = M.extract(fi,fi); Mfw = M.extract(fi,wi); Mww = M.extract(wi,wi)
    assert not Mww.has(w) and not Mww.has(k)
    return (Mff - Mfw*Mww.inv()*Mfw.H).applyfunc(sp.factor)
M = Mtot(E=1, c1=eps)
Meff = effective(M)
red = {n: reduce(Ms[n]) for n in ('E','c1','c2','c3','c4')}
ct = sp.symbols('ct1:5')
D = (Meff - (red['E'] + sum((ct[i]*red['c%d'%(i+1)] for i in range(4)), sp.zeros(19,19)))).applyfunc(lambda x: sp.numer(sp.together(x)))
eqs = set()
for x in D:
    x = sp.expand(x)
    if x != 0:
        for cf in sp.Poly(x, w, k).coeffs(): eqs.add(sp.factor(cf))
sol = sp.solve(list(eqs), ct, dict=True)
print('effective torsion-free coefficients for independent connection, (c1..c4)=(eps,0,0,0):', sol)
s = sol[0]
c1e,c2e,c3e,c4e = [sp.simplify(s[c]) for c in ct]
chk = (Meff - (red['E'] + c1e*red['c1']+c2e*red['c2']+c3e*red['c3']+c4e*red['c4'])).applyfunc(sp.simplify)
print('exact off-shell equality of 19x19 forms:', chk.is_zero_matrix)
c13=c1e+c3e; c14=c1e+c4e; c123=c1e+c2e+c3e
print('s2 =', sp.simplify(1/(1-c13)), ' s1 =', sp.simplify((2*c1e-c1e**2+c3e**2)/(2*c14*(1-c13))), ' s0 =', sp.simplify(c123*(2-c14)/(c14*(1-c13)*(2+c13+3*c2e))))
# direct: sector dets of the full 43-field theory at a=0
for m in (2,1,0):
    B = block(Mtot(E=1,c1=eps), m)
    num = {eps:R(1,3), w:R(7,5), k:1}
    r = B.subs(num).rank(); S = pick_minor(B,num,r)
    d = ddet(B.extract(S,S).subs(k,1))
    print('direct m',m,'rank',r,'det',d, ' W roots', sp.solve(sp.numer(sp.together(d)).subs(w,sp.sqrt(W)),W))
for ev in (R(1,4),R(1,2),2):
    Mn = Mtot(E=1,c1=ev)
    print('eps',ev,[residue_inertia(Mn,{k:1},float(sp.sqrt(s_))) for s_ in (1+ev,1+ev/2,1)])
for ev in (R(-1,4),):
    Mn = Mtot(E=1,c1=ev)
    print('eps',ev,[residue_inertia(Mn,{k:1},float(sp.sqrt(s_))) for s_ in (1+ev,1+ev/2,1)])
# general c1..c4 with independent connection: effective coefficients
Mg = Mtot(E=1,c1=c1,c2=c2,c3=c3,c4=c4)
num = {c1:R(1,3),c2:R(1,7),c3:R(2,11),c4:R(1,13)}
Me = effective(Mg.subs(num))
D = (Me - (red['E'] + sum((ct[i]*red['c%d'%(i+1)] for i in range(4)), sp.zeros(19,19))))
eqs=set()
for x in D:
    x = sp.expand(x)
    if x != 0:
        for cf in sp.Poly(x, w, k).coeffs(): eqs.add(cf)
print('generic c (numeric sample): effective exists?', sp.solve(list(eqs), ct, dict=True))
