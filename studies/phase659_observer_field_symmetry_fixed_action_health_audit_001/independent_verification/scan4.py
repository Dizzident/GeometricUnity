from health import *
import pickle, sys, random
random.seed(8)
MT = pickle.load(open('MT.pkl','rb'))
vals = [-8,-4,-2,-1,-R(1,2),-R(1,4),-R(1,8),0,R(1,8),R(1,4),R(1,2),1,2,4]
cnt=0; good=[]; fails={}; tried=set()
for trial in range(200000):
    arv = random.choice([R(1,4),1,4]); abv = random.choice([R(1,16),1,4]); ev = random.choice([R(1,8),R(1,4),R(1,2),1,3])
    t = tuple(random.choice(vals) for _ in range(3))
    key=(arv,abv,ev,t)
    if key in tried: continue
    tried.add(key)
    s = 2*t[0]+t[1]
    if not (2+2*s < 0 and 4-16*t[0]+16*t[1] > 0): continue
    if s==0 or not (-2*(1+(1-ev)*s)/(abv*s) > 0): continue
    cnt+=1
    Mfull = Mtot(E=1,ar=arv,ab=abv,c1=ev) + t[0]*MT['t1']+t[1]*MT['t2']+t[2]*MT['t3']
    ok=True; why=[]
    for kv in (0,R(1,4),1,4,16):
        o, iss, sh = health(kv=kv, Mfull=Mfull)
        if kv==0: iss=[i for i in iss if not i.startswith('static')]; o = not iss
        if not o:
            ok=False; why=['k=%s'%kv]+iss[:3]; break
    if ok:
        good.append(key); print('HEALTHY:', dict(ar=arv,ab=abv,eps=ev,t=t)); sys.stdout.flush()
    else:
        f = why[0]+' '+why[1].split(' ')[0]; fails[f]=fails.get(f,0)+1
    if cnt>=350: break
print('both blocks >0 + torsion-squared: candidates',cnt,'healthy',len(good)); print(fails)
