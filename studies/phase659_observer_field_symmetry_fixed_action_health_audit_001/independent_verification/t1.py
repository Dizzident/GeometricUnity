from an import *
R = sp.Rational
pt = {w:R(7,5), k:R(3,4)}
print('sector sizes', {m:VS[m].shape[1] for m in VS})
# generic rank / kernel
M = Mtot(E=R(3,2), ar=R(2,7), ab=R(5,3), c1=R(1,3))
print('full: rank', numrank(M,pt), 'of', NF, ' gauge rank', G.subs(pt).rank(), ' M*G=0', (M*G).applyfunc(sp.expand).is_zero_matrix)
M = Mtot(E=R(3,2), H=R(1,5), ar=R(2,7), ab=R(5,3), ax=R(1,9), c1=R(1,3), c2=R(1,7),c3=R(2,11),c4=R(1,13))
print('all terms: rank', numrank(M,pt))
# control (i): gravity alone
M = Mtot(E=E)
for m in (0,1,2):
    B = block(M,m)
    print('grav m',m,'size',B.shape[0],'rank',numrank(B,{**pt,E:1}))
B = block(M,2); print('grav m=2 det', ddet(B))
for sgn in (1,-1):
    print('grav E=%d: shell w=k=1 (nullity,pos,neg):'%sgn, residue_inertia(Mtot(E=sgn), {k:1}, 1.0))
# control (ii): gauge kinetic only
for nm in ('ar','ab'):
    for sgn in (1,-1):
        print('YM',nm,sgn, residue_inertia(Mtot(**{nm:sgn}), {k:1}, 1.0))
