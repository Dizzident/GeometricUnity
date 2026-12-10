from an import *
import gu, sys, random
R = sp.Rational
R4 = range(4)
def T(I,mu,nu):   # T^I_{mu nu}
    return gu.fh(I,nu,d=mu) - gu.fh(I,mu,d=nu) + gu.fw(mu,I,nu)*eta[nu] - gu.fw(nu,I,mu)*eta[mu]
def Tl(a,b,c): return eta[a]*T(a,b,c)
QT = {n: np.zeros((NJ,NJ),dtype=object) for n in ('t1','t2','t3')}
for n in QT: QT[n][:,:]=0
for a,b,c in itertools.product(R4,repeat=3):
    if b==c: continue
    g = eta[a]*eta[b]*eta[c]
    gu.addprod(QT['t1'], Tl(a,b,c), Tl(a,b,c), g)
    gu.addprod(QT['t2'], Tl(a,b,c), Tl(b,a,c), g)
for c in R4:
    V = sum((T(a,a,c) for a in R4), gu.Z())
    gu.addprod(QT['t3'], V, V, eta[c])
MT = {n: fourier(Q) for n,Q in QT.items()}
for n in MT: print(n,'gauge inv', (MT[n]*G).applyfunc(sp.expand).is_zero_matrix, 'commutes', (MT[n]*Jz-Jz*MT[n]).applyfunc(sp.expand).is_zero_matrix)
eps = sp.symbols('epsilon', real=True)
E,ar,ab,t1,t2,t3 = sp.symbols('E a_r a_b t1 t2 t3', real=True)
def MtotT(tv, **kw):
    return Mtot(**kw) + tv[0]*MT['t1'] + tv[1]*MT['t2'] + tv[2]*MT['t3']
M0 = MtotT((t1,t2,t3), E=E, ar=ar, ab=ab, c1=eps).subs(k,0)
num = {w:R(7,5),E:R(3,2),ar:R(2,7),ab:R(5,3),eps:R(1,3),t1:R(1,5),t2:R(1,9),t3:R(2,13)}
print('rank',M0.subs(num).rank())
for m in (2,):
    B = block(M0,m); r = B.subs(num).rank(); S = pick_minor(B,num,r)
    d = ddet(B.extract(S,S)); print('rest m',m,'det',d)
B = block(M0.subs({ab:0}),0); r = B.subs(num).rank(); S = pick_minor(B,num,r)
d = ddet(B.extract(S,S)); print('rest m 0 (a_b=0) det',d)
import pickle; pickle.dump(MT, open('MT.pkl','wb'))
