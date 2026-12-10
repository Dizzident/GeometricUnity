"""faster version of p5: split by J_z (momentum along z or zero) before the pencil analysis."""
import sympy as sp, itertools, random, sys
from sympy import Matrix, I, Rational as R, zeros, eye
from p5 import build, E, eta, gl, g, inertia
def hel_basis(withchi):
    N=16+(4 if withchi else 0)
    vecs={'t':(1,0,0,0),'z':(0,0,0,1),'+':(0,1,I,0),'-':(0,1,-I,0)}; mv={'t':0,'z':0,'+':1,'-':-1}
    # NOTE lower-index components; e+ lower vs upper differ by sign only -> same J_z labels
    cols=[];hel=[]
    for nm,v in vecs.items():
        for comp in range(4):
            c=zeros(N,1)
            for m in range(4): c[4*m+comp]=v[m]
            cols.append(c); hel.append(mv[nm]+(R(1,2) if comp in (0,2) else -R(1,2)))
    if withchi:
        for comp in range(4):
            c=zeros(N,1); c[16+comp]=1; cols.append(c); hel.append(R(1,2) if comp in (0,2) else -R(1,2))
    return Matrix.hstack(*cols),hel
def block_analyse(Kb):
    m=Kb.shape[0]; T=Kb.diff(E)
    d=sp.Poly(sp.expand(Kb.det(method='berkowitz')),E)
    ng=0
    if d.is_zero:
        rk=Kb.rank(); ng=m-rk; gp=None; random.seed(1)
        for t in range(6):
            Rm=Matrix(m,rk,lambda i_,j_: random.randint(-2,2)); Lm=Matrix(m,rk,lambda i_,j_: random.randint(-2,2))
            mn=sp.expand((Lm.T*Kb*Rm).det(method='berkowitz'))
            if mn!=0:
                pm=sp.Poly(mn,E); gp=pm if gp is None else sp.gcd(gp,pm)
        d=gp
    ok=True; notes=[]
    import numpy as np
    co=[complex(c) for c in d.all_coeffs()]
    rts=np.roots(co) if len(co)>1 else np.array([])
    Kf=sp.lambdify(E,Kb,'numpy'); Tn=np.array(T.tolist(),dtype=complex)
    used=np.zeros(len(rts),bool)
    for a_ in range(len(rts)):
        if used[a_]: continue
        cl=np.abs(rts-rts[a_])<1e-4; used|=cl; mult=int(cl.sum()); r=rts[cl].mean()
        if abs(r.imag)>1e-6: ok=False; notes.append("complex root %.4f%+.4fi"%(r.real,r.imag)); continue
        r=r.real
        Kn=np.array(Kf(r),dtype=complex); u_,s_,vh_=np.linalg.svd(Kn)
        nul=vh_[s_<1e-6*max(1,s_.max())].conj().T; geo=nul.shape[1]-ng
        Gm=nul.conj().T@Tn@nul; ev=np.linalg.eigvalsh((Gm+Gm.conj().T)/2)
        pos=int((ev>1e-7).sum()); neg=int((ev<-1e-7).sum())
        if geo!=mult: ok=False; notes.append("non-semisimple at E=%.4f (alg %d geo %d)"%(r,mult,geo))
        if neg>0: ok=False; notes.append("wrong-sign at E=%.4f (T on solutions: +%d -%d)"%(r,pos,neg))
        elif pos!=geo: ok=False; notes.append("null-norm at E=%.4f"%r)
    return ok,d.degree(),ng,sp.factor(d.as_expr()),notes
def analyse(K,label,withchi):
    U,hel=hel_basis(withchi)
    Kh=(U.H*K*U).applyfunc(sp.expand)
    tot=0;ok=True;out=[]
    for h in sorted(set(hel)):
        idx=[i for i,x in enumerate(hel) if x==h]
        for i in idx:
            for j in range(len(hel)):
                if hel[j]!=h: assert Kh[i,j]==0
        o,deg,ng,fac,notes=block_analyse(Kh.extract(idx,idx))
        tot+=deg; ok&=o; out.append("h=%s: gauge %d, deg %d, %s %s"%(h,ng,deg,fac,notes if notes else ""))
    print("  %-64s total deg=%2d -> Weyl/Majorana states=%s healthy=%s"%(label,tot,R(tot,2),ok)); 
    for o in out: print("        ",o)
    sys.stdout.flush()
    return ok,tot
if __name__=="__main__":
    k=R(3,4); p_mov=[E,0,0,k]; p_rest=[E,0,0,0]; s=-1
    print("== massless control"); 
    for s_ in (1,-1): analyse(build(p_mov,s_,0,0),"massless RS word s=%+d"%s_,False)
    print("== n=0: mass terms m(c1 gamma^{mu nu}+c2 eta^{mu nu}), m=1, moving frame k=3/4")
    for c1,c2 in ((1,0),(-1,0),(1,R(1,10)),(1,-1),(0,1),(1,-3),(1,R(1,2))):
        analyse(build(p_mov,s,c1,c2),"c1=%s c2=%s"%(c1,c2),False)
    print("== n=1 (i) tuned hard mass + spectator chi (w=+1 and w=-1)")
    for w in (1,-1):
        analyse(build(p_mov,s,1,0,True,w,0,R(1,2)),"c1=1,c2=0; chi spectator w=%d M=1/2"%w,True)
        analyse(build(p_mov,s,0,0,True,w,0,0),"   massless limit",True)
    print("== n=1 (ii) Stueckelberg-type locus")
    c1,c2,w,mu_,M,x,y=sp.symbols('c1 c2 w mu M x y')
    pp=sp.symbols('p0:4',real=True)
    K=build(list(pp),s,c1,c2,True,w,mu_,M)
    eqs=[]; ppl=[eta[m,m]*pp[m] for m in range(4)]
    for comp in range(4):
        eps=zeros(4,1); eps[comp]=1; d=zeros(20,1)
        for m in range(4): d[4*m:4*m+4,0]=ppl[m]*eps+x*gl[m]*eps
        d[16:20,0]=y*eps
        for e_ in (K*d): eqs+=sp.Poly(sp.expand(e_),*pp).coeffs()
    eqs=list(set(eqs))
    sols=sp.solve(eqs,[c2,mu_,M,x,y],dict=True)
    for so in sols: print("   gauge-invariance solution:",so)
    sys.stdout.flush()
    for so in sols:
        if so.get(y,1)==0 or so.get(mu_,1)==0: continue
        for c1v in (1,R(1,2)):
          for wsign in (1,-1):
            # choose w with the given sign such that the solution is real, if possible
            wv=None
            for cand in (R(3,2)*wsign, R(6)*wsign, R(1)*wsign, R(2,3)*wsign, R(3,8)*wsign,R(24)*wsign):
                num={kk:sp.simplify(v.subs({c1:c1v,w:cand})) for kk,v in so.items()}
                if all(v.is_rational for v in num.values()): wv=cand; break
            if wv is None:
                num={kk:sp.simplify(v.subs({c1:c1v,w:wsign})) for kk,v in so.items()}
                print("   c1=%s, sign(w)=%+d: no rational point tried; at w=%+d solution is"%(c1v,wsign,wsign),num); continue
            analyse(build(p_mov,s,c1v,num.get(c2,0),True,wv,num.get(mu_,0),num.get(M,0)),"Stueckelberg c1=%s w=%s %s"%(c1v,wv,{str(a):b for a,b in num.items()}),True)
            analyse(build(p_mov,s,0,0,True,wv,0,0),"   its massless limit",True)
    print("== n=1 generic mass-type terms on a strictly healthy kinetic member (w=1)")
    random.seed(3)
    for t in range(5):
        vals=[R(random.randint(-4,4),2) for _ in range(4)]
        if vals[0]==0: vals[0]=R(1)
        analyse(build(p_mov,s,vals[0],vals[1],True,1,vals[2],vals[3]),"random c1=%s c2=%s mu=%s M=%s"%tuple(vals),True)
