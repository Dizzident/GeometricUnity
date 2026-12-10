"""(h) free massive analysis. Dirac-doubled description: a complex 4-component vector-spinor psi_mu (16) + spinor chi (4).
A single RH Weyl vector-spinor with Majorana-type mass == a Majorana vector-spinor == 'half' of this complex field,
so (#states of the Weyl/Majorana theory) = (degree in E of det K)/2 and health is the same question.
L = Psi^dag K(p) Psi,  K = gamma0 [ s*gamma^{mu nu rho} p_nu + m(c1 gamma^{mu nu} + c2 eta^{mu nu}) ] on psi,
    w chibar pslash chi - M chibar chi,  mixing  mu_ ( psibar_mu gamma^mu chi + h.c.)
"""
import sympy as sp, itertools
from sympy import Matrix, I, Rational as R, zeros, eye
from sympy.combinatorics import Permutation
from p1 import g, gl, eta, g5, inertia
import functools
E = sp.symbols('E', real=True)
def gam2(m,n): return (g[m]*g[n]-g[n]*g[m])/2
def g3(m,n,r):
    if len({m,n,r})<3: return zeros(4)
    tot = zeros(4); idx=[m,n,r]
    for perm in itertools.permutations(range(3)):
        tot += Permutation(list(perm)).signature()*g[idx[perm[0]]]*g[idx[perm[1]]]*g[idx[perm[2]]]
    return tot/6
G3={k:g3(*k) for k in itertools.product(range(4),repeat=3)}
def build(p, s, c1, c2, withchi=False, w=0, mu_=0, M=0, xder=0):
    """indices: psi_mu with LOWER index mu stored; K^{mu rho} contracts lower-index fields."""
    pl=[eta[m,m]*p[m] for m in range(4)]
    pslash=sum((g[m]*pl[m] for m in range(4)),zeros(4))
    N=16+(4 if withchi else 0)
    K=zeros(N)
    for m in range(4):
        for r in range(4):
            blk_=s*sum((G3[(m,n,r)]*pl[n] for n in range(4)),zeros(4)) + c1*gam2(m,r) + c2*(eta[m,m] if m==r else 0)*eye(4)
            K[4*m:4*m+4,4*r:4*r+4]=g[0]*blk_
    if withchi:
        K[16:20,16:20]=g[0]*(w*pslash-M*eye(4))
        for m in range(4):
            # mu_ psibar_mu gamma^mu chi  + xder * psibar_mu p^mu chi-type derivative mixing (not used by default)
            B=g[0]*(mu_*g[m] + xder*p[m]*eye(4))
            K[4*m:4*m+4,16:20]+=B
            K[16:20,4*m:4*m+4]+=B.H
    return K.applyfunc(sp.expand)

def analyse(K, label, verbose=True):
    """generic pencil analysis in E at fixed spatial momentum: regular? degree, roots, semisimplicity, T-sign on root spaces."""
    N=K.shape[0]
    assert (K-K.H).applyfunc(sp.simplify)==zeros(N), "not Hermitian"
    T=K.diff(E)
    rk=K.rank()
    ng=N-rk
    if ng==0:
        gp=sp.Poly(K.det(method='berkowitz') if N<=8 else K.det(), E)
    else:
        import random; random.seed(1); gp=None
        for t in range(5):
            Rm=Matrix(N,rk,lambda i_,j_: random.randint(-2,2)); Lm=Matrix(N,rk,lambda i_,j_: random.randint(-2,2))
            mn=sp.expand((Lm.T*K*Rm).det())
            if mn!=0:
                pm=sp.Poly(mn,E); gp=pm if gp is None else sp.gcd(gp,pm)
        gp=gp.monic()
    fac=sp.factor(gp.as_expr())
    roots=sp.roots(gp,E)
    ok=True; notes=[]
    if sum(roots.values())!=gp.degree(): ok=False; notes.append("non-real/irrational roots present")
    tot=0
    for r,mult in roots.items():
        if not r.is_real: ok=False; notes.append("complex root %s"%r); continue
        Nn=K.subs(E,r).nullspace(); geo=len(Nn)-ng
        Nm=Matrix.hstack(*Nn); G=(Nm.H*T*Nm).applyfunc(sp.simplify); ine=inertia(G)
        tot+=geo
        if geo!=mult: ok=False; notes.append("non-semisimple at %s"%r)
        if ine[1]>0: ok=False; notes.append("wrong-sign at %s: T inertia on solutions %s"%(r,ine))
        elif ine[0]!=geo: ok=False; notes.append("null-norm at %s %s"%(r,ine))
    if verbose: print("  %-58s gauge=%d  divisor=%s  deg=%d -> Weyl/Majorana states=%s  healthy=%s %s"%(label,ng,fac,gp.degree(),sp.Rational(gp.degree(),2),ok,notes))
    return ok, gp.degree(), ng

if __name__=="__main__":
    p_rest=[E,0,0,0]; p_mov=[E,0,0,R(3,4)]
    print("== massless control (c1=c2=0), moving frame: sign s")
    for s in (1,-1):
        analyse(build(p_mov,s,0,0),"massless RS word, s=%+d"%s)
    s=-1
    print("== n=0: one vector-spinor, mass terms m(c1 gamma^{mu nu} + c2 eta^{mu nu}); m=1")
    for c1,c2 in ((1,0),(-1,0),(1,R(1,10)),(1,-R(1,10)),(1,1),(1,-1),(0,1),(1,-3),(2,-3),(1,R(1,2))):
        for pp,nm in ((p_rest,"rest"),(p_mov,"moving")):
            analyse(build(pp,s,c1,c2),"c1=%s c2=%s [%s]"%(c1,c2,nm))
    print("== n=1 (i): hard tuned mass + spectator chi (w=1, no mixing), chi massless or massive")
    for M in (0,R(1,2)):
        analyse(build(p_mov,s,1,0,True,1,0,M),"c1=1,c2=0, chi spectator M=%s [moving]"%M)
        analyse(build(p_mov,s,0,0,True,1,0,M),"MASSLESS limit of the same member (c1=0) M=%s"%M)
    print("== n=1 (ii): search the Stueckelberg-type locus: gauge symmetry delta psi_mu = p_mu eps + x gamma_mu eps, delta chi = y eps")
    c1,c2,w,mu_,M,x,y=sp.symbols('c1 c2 w mu M x y')
    pp=sp.symbols('p0:4',real=True)
    K=build(list(pp),s,c1,c2,True,w,mu_,M)
    eqs=[]
    ppl=[eta[m,m]*pp[m] for m in range(4)]
    for comp in range(4):
        eps=zeros(4,1); eps[comp]=1
        d=zeros(20,1)
        for m in range(4):
            v=ppl[m]*eps + x*gl[m]*eps
            d[4*m:4*m+4,0]=v
        d[16:20,0]=y*eps
        for e_ in (K*d): eqs+=sp.Poly(sp.expand(e_),*pp).coeffs()
    sols=sp.solve(eqs,[c2,mu_,M,x,y],dict=True)
    print("   solutions for (c2, mu, M, x, y) in terms of c1, w:")
    for so in sols: print("    ",so)
    for so in sols:
        if so.get(y,1)==0: continue
        for c1v,wv in ((1,1),(1,2),(R(1,2),1)):
            vals={c1:c1v,w:wv}
            num={k:sp.simplify(v.subs(vals)) for k,v in so.items()}
            if not all(v.is_real for v in num.values()):
                print("    (complex solution branch skipped for c1=%s,w=%s: %s)"%(c1v,wv,num)); continue
            Kn=build(p_mov,s,c1v,num.get(c2,0),True,wv,num.get(mu_,0),num.get(M,0))
            analyse(Kn,"Stueckelberg locus c1=%s w=%s %s [moving]"%(c1v,wv,{str(k):v for k,v in num.items()}))
            Kn=build(p_rest,s,c1v,num.get(c2,0),True,wv,num.get(mu_,0),num.get(M,0))
            analyse(Kn,"   same [rest]")
            analyse(build(p_mov,s,0,0,True,wv,0,0),"   its massless limit (all mass-type terms off)")
    print("== n=1 generic mass-type terms on a strictly healthy kinetic member (w=1): scan")
    import random; random.seed(3)
    for t in range(6):
        vals=[R(random.randint(-4,4),2) for _ in range(4)]
        if vals[0]==0: vals[0]=R(1)
        analyse(build(p_mov,s,vals[0],vals[1],True,1,vals[2],vals[3]),"random c1=%s c2=%s mu=%s M=%s"%tuple(vals))
