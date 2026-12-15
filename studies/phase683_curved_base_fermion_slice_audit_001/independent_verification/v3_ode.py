# Item 3: my own matching function for the 3x3 block (other Clifford sign, sigma=+1).
#   z = sqrt(u) = exp(-tau/2);  z dPhi/dz = -2 (N0 + z N1 + z^2 N2) Phi
# Regular end z->0: Frobenius series (entire) for the complex decaying pair; irregular end: Taylor-step continuation
# inward from large z starting on e2 (the recessive solution at infinity is dominant inward).
import mpmath as mp, sys
def mats(eps, F, c0=(99,105), c1=(132,120), kshift=None):
    r3=F.sqrt(3)
    N0=[[c0[0]*eps, r3, 0],[-r3, -c0[1]*eps, 0],[0,0,c0[1]*eps]]
    N1=[[0,0,0],[0,0,2],[0,-2,0]]
    N2=[[-c1[0]*eps,0,0],[0,c1[1]*eps,0],[0,0,-c1[1]*eps]]
    return N0,N1,N2
def mv(M,v): return [sum(M[i][j]*v[j] for j in range(3)) for i in range(3)]
def solve3(M,b,F):
    # tiny gaussian elimination
    A=[row[:]+[b[i]] for i,row in enumerate(M)]
    for i in range(3):
        p=max(range(i,3),key=lambda r:abs(A[r][i])); A[i],A[p]=A[p],A[i]
        for r in range(i+1,3):
            f=A[r][i]/A[i][i]
            for c in range(i,4): A[r][c]-=f*A[i][c]
    x=[0,0,0]
    for i in (2,1,0):
        x[i]=(A[i][3]-sum(A[i][j]*x[j] for j in range(i+1,3)))/A[i][i]
    return x
def frob(eps, zm, F, tol, c0=(99,105), c1=(132,120), branch=+1):
    N0,N1,N2=mats(eps,F,c0,c1)
    a1=c0[0]*eps; a9=c0[1]*eps
    # x^2 + (a9-a1) x + 3 - a1 a9 = 0
    disc=((a9-a1)/2)**2-(3-a1*a9)
    x=-(a9-a1)/2+branch*F.sqrt(F.mpc(disc))
    rho=-2*x
    cm2=[0,0,0]; cm1=[0,0,0]; c=[F.sqrt(3), x-a1, 0]
    tot=c[:]; n=0; zp=1
    while True:
        n+=1; zp*=zm
        M=[[ (rho+n)*(i==j)+2*N0[i][j] for j in range(3)] for i in range(3)]
        rhs=[-2*(a+b) for a,b in zip(mv(N1,c),mv(N2,cm1))]
        cn=solve3(M,rhs,F)
        cm1=c; c=cn
        t=[ci*zp for ci in c]; tot=[a+b for a,b in zip(tot,t)]
        if n>20 and max(abs(q) for q in t)<tol*max(abs(q) for q in tot) and max(abs(ci*zp) for ci in cm1)/zm<tol*max(abs(q) for q in tot): break
        if n>4000: raise RuntimeError
    zr=F.exp(rho*F.log(zm)) if hasattr(F,'mpc') else zm**rho
    return [zr*q for q in tot], x
def tstep(eps, c, h, v, F, nt, c0=(99,105), c1=(132,120)):
    N0,N1,N2=mats(eps,F,c0,c1)
    A=[[N0[i][j]+c*N1[i][j]+c*c*N2[i][j] for j in range(3)] for i in range(3)]
    Bm=[[N1[i][j]+2*c*N2[i][j] for j in range(3)] for i in range(3)]
    pm2=[0,0,0]; pm1=[0,0,0]; p=v[:]; tot=v[:]; hp=1
    for n in range(nt):
        t1=mv(A,p); t2=mv(Bm,pm1); t3=mv(N2,pm2)
        pn=[(-2*(t1[i]+t2[i]+t3[i])-n*p[i])/(c*(n+1)) for i in range(3)]
        pm2=pm1; pm1=p; p=pn; hp*=h
        tot=[a+b*hp for a,b in zip(tot,p)]
    return tot
def inward(eps, zm, F, Z=None, nt=110, digits=40, c0=(99,105), c1=(132,120)):
    if Z is None:
        Z=F.sqrt(zm*zm + digits*2.31/(2*c1[1]*abs(eps)))   # contamination exp(-240 eps dZ^2)
    v=[0,1,0]; c=Z
    while c>zm*1.0000001:
        cn=max(zm, c*2/3)
        v=tstep(eps,c,cn-c,v,F,nt,c0,c1)
        s=max(abs(q) for q in v); v=[q/s for q in v]
        c=cn
    return v
def delta(eps, F, zm=1, tol=None, nt=110, digits=40, c0=(99,105), c1=(132,120)):
    if tol is None: tol=F.mpf(10)**(-digits-5)
    ph,x=frob(eps,zm,F,tol,c0,c1); w=inward(eps,zm,F,None,nt,digits,c0,c1)
    if F.im(x)==0:
        ph2,x2=frob(eps,zm,F,tol,c0,c1,branch=-1)
        re=[F.re(q) for q in ph]; im=[F.re(q) for q in ph2]
    else:
        re=[F.re(q) for q in ph]; im=[F.im(q) for q in ph]
    d=(re[0]*(im[1]*w[2]-im[2]*w[1])-re[1]*(im[0]*w[2]-im[2]*w[0])+re[2]*(im[0]*w[1]-im[1]*w[0]))
    nr=F.sqrt(sum(q*q for q in re)*sum(q*q for q in im))
    return d/nr
if __name__=="__main__":
    mode=sys.argv[1]
    if mode=="scan":
        lo=float(sys.argv[2]); hi=float(sys.argv[3]); st=float(sys.argv[4]); hq=len(sys.argv)>5; mp.mp.dps=45 if hq else 22
        prev=None; x=lo; out=[]
        while x<=hi+1e-12:
            d=delta(1/mp.mpf(x), mp.mp, digits=35, nt=120) if hq else delta(1/mp.mpf(x), mp.mp, digits=16, nt=60)
            if prev is not None and (d>0)!=(prev[1]>0): print("sign change between 1/eps=",prev[0],"and",x, flush=True)
            out.append((x,float(d))); prev=(x,d); x+=st
        import json; json.dump(out,open(f"scan_{lo}_{hi}_{st}.json","w"))
        print("scan done", len(out), "points; min |delta|", min(abs(o[1]) for o in out))
    if mode=="refine":
        mp.mp.dps=int(sys.argv[2])
        for a,b in [(67,68),(125,126),(183,184),(242,243),(301,302),(361,362)]:
            f=lambda t: delta(1/t, mp.mp, digits=mp.mp.dps-8, nt=int(2.2*mp.mp.dps)+20)
            r=mp.findroot(f,(mp.mpf(a),mp.mpf(b)),solver='anderson',tol=mp.mpf(10)**(-(mp.mp.dps-10)),verify=False)
            print("1/eps =",mp.nstr(r,32),"  eps =",mp.nstr(1/r,34), flush=True)
