from health import *
import pickle
MT = pickle.load(open('MT.pkl','rb'))
good = pickle.load(open('good3.pkl','rb'))
from collections import Counter
print('healthy by (ab,eps):', Counter((g[1],g[2]) for g in good))
arv,abv,ev,t = 1,0,R(1,4),(-1,-R(1,2),0)
Mfull = Mtot(E=1,ar=arv,ab=abv,c1=ev) + t[0]*MT['t1']+t[1]*MT['t2']+t[2]*MT['t3']
print('generic rank', Mfull.subs({w:R(17,13),k:R(3,7)}).rank())
for kv in (0,R(1,100),R(1,8),R(1,2),1,R(3,2),2,3,5,8,32,100):
    o, iss, sh = health(kv=kv, Mfull=Mfull)
    iss=[i for i in iss if not (kv==0 and i.startswith('static'))]
    pos = sorted((m_, round(w_.real**2,5), s_) for m_,w_,mu_,s_ in sh if w_.real>0)
    print('k',kv,'issues',iss,'n_modes(w>0)',len(pos))
    if kv in (0,1,32): print('    ', pos)
# exact check in one sector at k=1: all roots real via Sturm count
M1 = Mfull.subs(k,1)
for m in (2,1,0):
    B = block(M1,m); r = B.subs({w:R(17,13)}).rank()
    S = pick_minor(B,{w:R(17,13)},r)
    d = sp.Poly(sp.expand(B.extract(S,S).to_DM().det().as_expr()), w)
    dW = sp.Poly(sp.expand(d.as_expr().subs(w,sp.sqrt(W))), W) if all(e_[0]%2==0 for e_ in d.monoms()) else None
    if dW is not None:
        sf = sp.Poly(sp.sqf_part(dW.as_expr()),W)
        print('m',m,'deg in W',dW.degree(),'squarefree deg',sf.degree(),'real roots',sp.count_roots(sf),'positive roots', sp.count_roots(sf,0,None), 'factor', sp.factor(dW.as_expr()))
