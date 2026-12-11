import numpy as np, time, sys, json
from fractions import Fraction as Fr
from multiprocessing import Pool
from cl import *
from mla import *
from t4 import charN, mult, PR
def ratrec(a,m):
    # rational reconstruction a mod m -> n/d, |n|,d < sqrt(m/2)
    r0,r1=m,a%m; s0,s1=0,1; B=int((m//2)**0.5)
    while r1>B:
        q=r0//r1; r0,r1=r1,r0-q*r1; s0,s1=s1,s0-q*s1
    if s1<0: r1,s1=-r1,-s1
    return Fr(r1,s1)
def crt(rs,ms):
    x=0; M=1
    for r,m in zip(rs,ms):
        t=((r-x)*pow(M,-1,m))%m; x+=M*t; M*=m
    return x,M
def one(args):
    name,P,tau,epsC,kind,cs,cnorm,s=args
    P=np.array(P); tau=np.array(tau); pp=int((ETA*P*P).sum()); st=int(tau.sum())
    mus=sorted(set(abs(st-2*int(t)) for t in tau))
    out={"name":name,"pp":pp,"epsC":epsC,"cs":cs,"cnorm":cnorm,"kind":kind}
    sqs=[]
    for p in PR[:4]:
        cp=charN(P,tau,epsC,kind,p,s,cs,cnorm)
        k0,rest=mult(cp,[0,1],p)
        shells={}
        for mu in mus:
            for sg in (1,-1):
                k,rest=mult(rest,[(-sg*mu*mu)%p,0,pp%p],p)
                if k: shells["%+d*%d^2"%(sg,mu)]=2*k
        if len(rest)>1:
            sq,_=pdivmod(rest,pgcd(rest,pderiv(rest,p),p),p)
            sq=[x*pow(sq[-1],p-2,p)%p for x in sq]
            e=(len(rest)-1)//(len(sq)-1)
            pw=[1]
            ok=(ppow(sq,e,p)==[x*pow(rest[-1],p-2,p)%p for x in rest])
        else: sq=[1]; e=0; ok=True
        sqs.append(sq)
        if p==PR[0]: out.update({"zero_mult":k0,"shell_mults(z=n^2 p.p)":shells,"cofactor_deg":len(rest)-1,"sqfree_deg":len(sq)-1,"power":e,"is_perfect_power":ok})
    d=len(sqs[0])-1
    if d>0 and all(len(q)==d+1 for q in sqs) and d%2==0 and all(q[i]==0 for q in sqs for i in range(1,d,2)):
        dz=d//2; coef=[]
        for i in range(dz+1):
            rs=[q[2*i]*pow(pp,(dz-i),p)%p for q,p in zip(sqs,PR[:4])]
            x3,M3=crt(rs[:3],PR[:3]); x4,M4=crt(rs,PR[:4])
            f3=ratrec(x3,M3); f4=ratrec(x4,M4)
            coef.append(f4); 
            if f3!=f4: out["WARN_recon"]=True
        out["z_poly(low->high)"]=[str(c) for c in coef]
        rts=np.roots([float(c) for c in coef[::-1]])
        out["z_roots_float"]=[("%.4f"%r.real if abs(r.imag)<1e-9 else "%.4f%+.4fi"%(r.real,r.imag)) for r in rts]
    else:
        out["sqfree_mod_p0"]=sqs[0] if d<=12 else "deg %d"%d
    return out
if __name__=="__main__":
    which=sys.argv[1]
    Ps={"e0":[1]+[0]*13,"e1":[0,1]+[0]*12,"I":[0]*13+[1],"hmix(pp=2)":[3,1,-1,2]+[0]*9+[1],"hmix(pp=-5)":[1,2,1,0]+[0]*9+[1],
        "S01":[0]*4+[1]+[0]*9,"S12":[0]*7+[1]+[0]*6,"fmix(pp=6)":[0]*4+[1,0,2,0,1,3,0,0,1,0],
        "mixed1(pp=7)":[2,1,0,-1,1,0,2,1,0,1,3,0,0,1],"mixed2(pp=-18)":[1,-2,3,1,0,4,1,-1,2,0,1,1,-3,2],"mixed3(pp=1)":[1,0,0,0,0,0,1,1,0,0,0,0,0,0]}
    jobs=[]
    if which=="plain":
        for k,P in Ps.items():
            for e in (1,-1): jobs.append((k,P,list(TAU),e,"plain",1,1,1))
    if which=="plain2":
        for k in ["hmix(pp=2)","hmix(pp=-5)","fmix(pp=6)","mixed1(pp=7)","mixed2(pp=-18)"]:
            for e in (1,-1): jobs.append((k,Ps[k],list(TAU),e,"plain",1,1,1))
    if which=="variants":
        t3=[19,19,19,19]+[13]*9+[23]
        tg=[3,5,7,11,13,17,19,23,29,31,37,41,43,47]
        for k in ["e0","mixed1(pp=7)"]:
            P=Ps[k]
            jobs.append((k+" cs=-1",P,list(TAU),1,"plain",-1,1,1))
            jobs.append((k+" cnorm=2",P,list(TAU),1,"plain",1,2,1))
            jobs.append((k+" cnorm=-3",P,list(TAU),-1,"plain",1,-3,1))
            jobs.append((k+" tau3(19,23tr,13)",P,t3,1,"plain",1,1,1))
            jobs.append((k+" tau generic",P,tg,1,"plain",1,1,1))
            jobs.append((k+" tau uniform 7",P,[7]*14,1,"plain",1,1,1))
    if which=="chiral":
        for k in ["e0","e1","S01","S12","hmix(pp=2)","fmix(pp=6)","mixed1(pp=7)","mixed2(pp=-18)"]:
            jobs.append((k,Ps[k],list(TAU),1,"chiral",1,1,1))
        jobs.append(("mixed1 s=-1 eps=-1",Ps["mixed1(pp=7)"],list(TAU),-1,"chiral",1,1,-1))
        jobs.append(("mixed1 cs=-1",Ps["mixed1(pp=7)"],list(TAU),1,"chiral",-1,1,1))
        jobs.append(("mixed1 cnorm=2",Ps["mixed1(pp=7)"],list(TAU),1,"chiral",1,2,1))
    with Pool(4) as pool:
        for r in pool.imap(one,jobs):
            print(json.dumps(r),flush=True)
