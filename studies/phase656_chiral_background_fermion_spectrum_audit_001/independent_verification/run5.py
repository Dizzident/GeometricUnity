from model import *
import numpy as np, time, random
from run4 import residue
random.seed(656)
B=-(C0@g5); S=kinetic(B,-1); Z=np.zeros((56,56),dtype=np.int64)
# --- control: one half alone is chiral ---
def half_table(sign,p):
    Hb=Hbig(S,Z,p); tab={}
    for h in HS:
        for q in QS:
            st=np.vstack([Hb,big(Jz2)-h*Jc,big(Q2)-q*Jc,big(Pg)-sign*np.eye(112,dtype=np.int64)])
            d=112-rank(st)
            if d: tab[(h,q)]=d//2
    return tab
for sign in (1,-1):
    tn=half_table(sign,(1,0,0,1)); tg=half_table(sign,(Fraction(1,3),0,0,1))
    net={k:tn.get(k,0)-tg.get(k,0) for k in tn}; net={k:v for k,v in net.items() if v}
    print("CONTROL free half P=%+d massless:"%sign,dict(sorted(net.items()))," index:",index(net))
# --- families ---
fam={}
for s in (1,-1):
    for nmC,Cm in (("Cs",C0),("Ca",Ca)):
        fam[(s,nmC)]=[(n,asym(Bm)) for n,Bm in words(T0(s),Cm)]
def rnd(ws,k=None):
    A=np.zeros((56,56),dtype=np.int64)
    for n,a in ws:
        A=A+random.choice([-7,-6,-5,-4,-3,-2,-1,1,2,3,4,5,6,7])*a
    return A
results=[]
def analyse(label,A,charges=True):
    t=time.time()
    assert (A.T==-A).all()
    r=massless(S,A,charges)
    idx=index(r['table']) if charges else {h:v-r['table'].get(-h,0) for h,v in r['table'].items() if h>0 and v!=r['table'].get(-h,0)}
    res=residue(S,A)
    nphys=sum(r['table'].values())
    print(f"{label:38s} nullker {r['null']:2d} gauge {r['gauge']:2d} massless {nphys:2d} residue {tuple(int(x) for x in res)} index {idx if idx else 0}  tbl {dict(sorted(r['table'].items()))}",flush=True)
    results.append((label,idx,r,res))
analyse("free",Z)
for s in (1,-1):
    ws=fam[(s,"Ca")]+fam[(s,"Cs")]
    for i in range(8): analyse(f"generic family s={s:+d} #{i}",rnd(ws))
for i in range(8):
    analyse(f"generic mixed-s (extended) #{i}",rnd(fam[(1,'Ca')]+fam[(-1,'Ca')]+fam[(1,'Cs')]+fam[(-1,'Cs')]))
# single words (special members)
for s in (1,-1):
    seen=[]
    for n,a in fam[(s,"Ca")]:
        if not a.any(): continue
        analyse(f"single s={s:+d} {n}",a)
import pickle; pickle.dump([(l,i,r['table'],r['null'],r['gauge'],res) for l,i,r,res in results],open("res5.pkl","wb"))
bad=[l for l,i,_,_ in results if i]
print("MEMBERS:",len(results),"with nonzero index:",bad)
