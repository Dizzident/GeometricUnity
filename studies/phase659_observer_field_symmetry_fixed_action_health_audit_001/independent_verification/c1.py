from an import *
R = sp.Rational
eps = sp.symbols('epsilon', real=True)
E,ar,ab,H,ax = sp.symbols('E a_r a_b H a_x', real=True)
print('eps=2,a=0: rank', Mtot(E=1,c1=2).subs({w:R(7,5),k:R(3,4)}).rank(), ' eps=2, ab=1:', Mtot(E=1,c1=2,ab=1).subs({w:R(7,5),k:R(3,4)}).rank())
def rest(M, num, label):
    M0 = M.subs(k,0)
    print(label, 'full rank at k=0, generic w:', M0.subs(num).rank())
    for m in (2,1,0):
        B = block(M0,m)
        r = B.subs(num).rank(); S = pick_minor(B,num,r)
        d = ddet(B.extract(S,S))
        print('  m',m,'size',B.shape[0],'rank',r,'det',d)
        nd = sp.numer(sp.together(d)).subs(w,sp.sqrt(W))
        print('     W roots', sp.roots(sp.Poly(sp.expand(nd),W)) if not nd.has(sp.sqrt) else sp.solve(nd,W))
num = {w:R(7,5),E:R(3,2),ar:R(2,7),ab:R(5,3),eps:R(1,3),H:R(1,5),ax:R(1,9)}
rest(Mtot(E=E,ar=ar,ab=ab,c1=eps), num, 'PARITY-EVEN')
rest(Mtot(E=E,ab=ab,c1=eps), num, 'a_rot=0')
