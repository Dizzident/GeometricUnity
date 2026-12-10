from an import *
R = sp.Rational
eps = sp.symbols('epsilon', real=True)
E,ar,ab,H,ax = sp.symbols('E a_r a_b H a_x', real=True)
num = {w:R(7,5),E:R(3,2),ar:R(2,7),ab:R(5,3),eps:R(1,3),H:R(1,5),ax:R(1,9)}
M0 = Mtot(E=E,H=H,ar=ar,ab=ab,ax=ax,c1=eps).subs(k,0)
print('rank', M0.subs(num).rank())
res = {}
for m in (2,1,0):
    B = block(M0,m)
    r = B.subs(num).rank(); S = pick_minor(B,num,r)
    d = ddet(B.extract(S,S))
    print('m',m,'rank',r,'det',d)
    res[m]=d
import pickle; pickle.dump(res, open('rest_odd.pkl','wb'))
