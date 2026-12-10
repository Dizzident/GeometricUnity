from health import *
import sys, random
random.seed(5)
eps = sp.symbols('epsilon', real=True); ab_ = sp.symbols('a_b', real=True)
# symbolic slice a_r=0
M = Mtot(E=1, ab=ab_, c1=eps).subs(k,1)
num = {w:R(7,5), ab_:R(5,3), eps:R(1,3)}
for m in (2,1,0):
    B = block(M,m); r = B.subs(num).rank(); S = pick_minor(B,num,r)
    d = ddet(B.extract(S,S))
    print('slice m',m,'rank',r,'det',d)
    nd = sp.numer(sp.together(d)).subs(w,sp.sqrt(W)); print('    W roots', [sp.factor(s) for s in sp.solve(nd,W)])
print('claimed W2', sp.factor(1+eps/(1+ab_/2)), ' W1', sp.factor(1+eps/(2*(1+ab_/4))))
sys.stdout.flush()
# scan with Holst H and cross a_x
cnt=0; good=[]; fails={}
Hs = [R(1,2),1,2,-1,4]
for trial in range(400):
    Hv = random.choice(Hs)
    emin = 1+1/sp.Integer(1)/Hv**2
    ev = emin + random.choice([R(1,4),1,3,10])
    arv = random.choice([R(1,16),R(1,2),1,4,-R(1,2),-1])
    abv = random.choice([0,R(1,16),R(1,2),1,4,16])
    axv = random.choice([0,0,R(1,4),-R(1,4),1,-1])
    A = arv + 2*Hv*axv + Hv**2*abv
    if A <= 0: continue
    cnt+=1
    ok=True; why=[]
    for kv in (R(1,4),1,4,16):
        o, iss, sh = health(kv=kv, E=1,H=Hv,ar=arv,ab=abv,ax=axv,c1=ev)
        if not o:
            ok=False; why = ['k=%s'%kv]+iss[:3]; break
    if ok: good.append((Hv,ev,arv,abv,axv)); print('HEALTHY at k in {1/4,1,4,16}:', dict(H=Hv,eps=ev,ar=arv,ab=abv,ax=axv)); sys.stdout.flush()
    else:
        key = why[1].split(' ')[0]; fails[key]=fails.get(key,0)+1
        if cnt<=8: print('  fail', dict(H=Hv,eps=ev,ar=arv,ab=abv,ax=axv), why)
print('scanned',cnt,'healthy',len(good),'failure types',fails)
