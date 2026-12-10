from health import *
import sys, random
random.seed(11)
eps = sp.symbols('epsilon', real=True); H_ = sp.symbols('H', real=True)
M = Mtot(E=1, H=H_, c1=eps).subs(k,1)
num = {w:R(7,5), H_:R(5,3), eps:R(1,3)}
for m in (2,-2,1,-1,0):
    B = block(M,m); r = B.subs(num).rank(); S = pick_minor(B,num,r)
    d = ddet(B.extract(S,S))
    nd = sp.numer(sp.together(d))
    print('a=0 with Holst: m',m,'rank',r,' w roots', [sp.factor(s) for s in sp.solve(nd,w)])
sys.stdout.flush()
cnt=0; good=[]; fails={}
for trial in range(500):
    Hv = random.choice([R(1,2),1,2,-1,4])
    ev = -2*(1+1/sp.Integer(1)/Hv**2) - random.choice([R(1,4),1,3,10])
    arv = random.choice([R(1,16),R(1,2),1,-R(1,16),-R(1,2),-1,-4])
    abv = random.choice([0,-R(1,16),-R(1,2),-1,-4,1])
    axv = random.choice([0,0,R(1,4),-R(1,4),1,-1])
    A = arv + 2*Hv*axv + Hv**2*abv
    if A >= 0 : continue
    cnt+=1
    ok=True; why=[]
    for kv in (R(1,4),1,4,16):
        o, iss, sh = health(kv=kv, E=1,H=Hv,ar=arv,ab=abv,ax=axv,c1=ev)
        if not o:
            ok=False; why = ['k=%s'%kv]+iss[:3]; break
    if ok: good.append((Hv,ev,arv,abv,axv)); print('HEALTHY at k in {1/4,1,4,16}:', dict(H=Hv,eps=ev,ar=arv,ab=abv,ax=axv)); sys.stdout.flush()
    else:
        key = why[1].split(' ')[0]; fails[key]=fails.get(key,0)+1
        if cnt<=5: print('  fail', dict(H=Hv,eps=ev,ar=arv,ab=abv,ax=axv), why)
    if cnt>=150: break
print('region A<0, eps<-2(1+E^2/H^2): scanned',cnt,'healthy',len(good),'failure types',fails)
