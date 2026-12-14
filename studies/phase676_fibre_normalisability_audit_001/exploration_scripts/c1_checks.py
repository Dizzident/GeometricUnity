# exact checks (sympy rationals / symbols). No floats in verdicts.
import sympy as sp, itertools, random
from sympy import Rational as R
lam=sp.Symbol('lam')
res={}
def metric_at(gam_fn, coords, pt, extra=None):
    """Gram matrix of tr(g^-1 dg g^-1 dg) - lam tr(g^-1 dg)^2 at pt in given coords"""
    gam=gam_fn(coords); sub=dict(zip(coords,pt))
    g0=gam.subs(sub); gi=g0.inv()
    D=[gi*gam.diff(c).subs(sub) for c in coords]
    n=len(coords)
    return sp.Matrix(n,n,lambda a,b: sp.expand((D[a]*D[b]).trace()-lam*D[a].trace()*D[b].trace()))
# ---------- C1: LDL coordinates on F_4
d=sp.symbols('d1:5'); nn=sp.symbols('n12 n13 n14 n23 n24 n34')
pairs=[(0,1),(0,2),(0,3),(1,2),(1,3),(2,3)]
def Nmat(nv):
    N=sp.eye(4)
    for (i,j),v in zip(pairs,nv): N[i,j]=v
    return N
def gam_fn(c):
    dd=c[:4]; N=Nmat(c[4:]); return N*sp.diag(*dd)*N.T
coords=list(d)+list(nn)
random.seed(7)
okC1=True; sigs=set(); dets=[]
for trial,signs in enumerate([(1,-1,-1,-1),(-1,1,-1,-1),(-1,-1,1,-1),(-1,-1,-1,1),(-1,1,1,1),(1,1,-1,1)]):
    pt=[signs[i]*R(random.randint(1,9),random.randint(1,9)) for i in range(4)]+[R(random.randint(-9,9),random.randint(1,5)) for _ in range(6)]
    G=metric_at(gam_fn,coords,pt)
    # formula
    N=Nmat(nn); sub=dict(zip(coords,pt))
    Ninv=N.inv()
    th=[ (Ninv*N.diff(c)).subs(sub) for c in coords]   # theta(∂_c)
    F=sp.zeros(10,10)
    for a in range(10):
        for b in range(10):
            v=0
            la=[ (1/pt[i] if a==i else 0) for i in range(4)]
            lb=[ (1/pt[i] if b==i else 0) for i in range(4)]
            v+=sum(x*y for x,y in zip(la,lb))-lam*sum(la)*sum(lb)
            for (i,j) in pairs:
                v+=2*pt[j]/pt[i]*th[a][i,j]*th[b][i,j]
            F[a,b]=sp.expand(v)
    okC1&= (sp.simplify(G-F)==sp.zeros(10,10))
    # determinant in (log d, n) coords: multiply rows/cols by d_i
    S=sp.diag(*(list(pt[:4])+[1]*6)); Gl=S*G*S
    detl=sp.factor(Gl.det()); prod=1
    for (i,j) in pairs: prod*=pt[j]/pt[i]
    dets.append(sp.simplify(detl/prod))
    G12=Gl.subs(lam,R(1,2)); ev=G12.eigenvals()
    # signature via exact inertia: use LDL-free method: count sign of char poly roots through Descartes (all roots real)
    cp=sp.Poly(G12.charpoly().as_expr(), sp.Symbol('lambda'))
    co=cp.all_coeffs(); 
    pos=sum(1 for x,y in zip(co,co[1:]) if x*y<0)  # Descartes exact for real-rooted polys
    sigs.add((signs,pos,10-pos))
res['C1 LDL metric formula']=okC1
res['C1 det(log d,n coords)/prod(d_j/d_i)']=set(dets)
res['C1 signatures at lam=1/2 (signs,(+,-))']=sorted(sigs)
# ---------- C2: embedding Gamma=[[gam+bb^T,b],[b^T,1]]
g=sp.symbols('g11 g12 g13 g14 g22 g23 g24 g33 g34 g44'); b=sp.symbols('b1:5')
idx=[(0,0),(0,1),(0,2),(0,3),(1,1),(1,2),(1,3),(2,2),(2,3),(3,3)]
def gam10(c):
    M=sp.zeros(4,4)
    for (i,j),v in zip(idx,c): M[i,j]=v; M[j,i]=v
    return M
def Gam(c):
    ga=gam10(c[:10]); bb=sp.Matrix(c[10:]); 
    return sp.Matrix(sp.BlockMatrix([[ga+bb*bb.T,bb],[bb.T,sp.Matrix([[1]])]]))
c14=list(g)+list(b); okC2=True
for trial in range(3):
    while True:
        pt=[R(random.randint(-6,6),random.randint(1,4)) for _ in range(14)]
        if gam10(pt[:10]).det()!=0: break
    lp=sp.Symbol('lam')
    GX=metric_at(Gam,c14,pt)
    ga0=gam10(pt[:10]); gi=ga0.inv()
    D=[gi*gam10(c14[:10]).diff(c) for c in c14]
    F=sp.zeros(14,14)
    for a_ in range(14):
        for b_ in range(14):
            v=(D[a_]*D[b_]).trace()-lam*D[a_].trace()*D[b_].trace()
            if a_>=10 and b_>=10: v+=2*gi[a_-10,b_-10]
            F[a_,b_]=sp.expand(v)
    okC2&=(sp.simplify(GX-F)==sp.zeros(14,14))
res['C2 slice Gamma_55=1 of GL(5)/O metric = Y metric with h=2,L=1, same lam']=okC2
# ---------- C3: exponents Gram, c0
mu1=lam/(1-4*lam); Ginv=sp.eye(4)+mu1*sp.ones(4,4)
assert sp.simplify(Ginv*(sp.eye(4)-lam*sp.ones(4,4))-sp.eye(4))==sp.zeros(4,4)
al=sp.Matrix([[1,-1,0,0],[0,1,-1,0],[0,0,1,-1],[0,0,0,1]])
Gram=sp.simplify(al*Ginv*al.T); res['C3 Gram']=Gram.tolist(); res['C3 Gram det']=sp.factor(Gram.det())
rhoY=sp.Matrix([[-2,-1,0,1]]); rhoF=sp.Matrix([[R(-3,2),R(-1,2),R(1,2),R(3,2)]])
c0Y=sp.factor((rhoY*Ginv*rhoY.T)[0]/4); c0F=sp.factor((rhoF*Ginv*rhoF.T)[0]/4)
res['C3 c0_Y']=(c0Y,c0Y.subs(lam,R(1,2)),c0Y.subs(lam,R(1,5))); res['C3 c0_F']=(c0F,c0F.subs(lam,R(1,2)))
res['C3 c0_Y-c0_F']=sp.factor(c0Y-c0F)
# vector v with alpha_i(v)=eps_i exists for all sign patterns: al invertible
res['C3 det alpha']=al.det()
# chamber signs
ch={}
for pos in range(4):
    s=[-1]*4; s[pos]=1; s5=s+[1]
    ch[tuple(s)]=[s5[i]*s5[i+1] for i in range(4)]
res['C3 eps per chamber (gamma sig (1 plus,3 minus), h>0)']=ch
ch2={}
for pos in range(4):
    s=[1]*4; s[pos]=-1; s5=s+[1]
    ch2[tuple(s)]=[s5[i]*s5[i+1] for i in range(4)]
res['C3 eps per chamber (gamma sig (3 plus,1 minus), h>0)']=ch2
# ---------- C6: phase675 scalar symbol re-derived from reduced (tau, eta) metric and density
s,sig,xi=sp.symbols('s sig xi'); mu=lam/(4*lam-1)
M2=sp.Matrix([[1-lam,-lam],[-lam,R(1,3)-lam]])   # coords (tau=log|xi|, eta=log|det q|), gamma=g^-1 block (q, xi)
Mi=M2.inv()
# density of Y-measure on P1-invariant functions: |det q|^(-1/2)|xi|^(3/2) * |det gamma|^(-1/2) , det gamma = xi det q
dlog=sp.Matrix([[R(3,2)-R(1,2), -R(1,2)-R(1,2)]])
# mode |det g|^(sig/2)|xi|^(s/2) = |xi|^(s/2-sig/2)|det q|^(-sig/2)
p=sp.Matrix([[s/2-sig/2,-sig/2]])
sym=sp.expand((p*Mi*p.T)[0]+(dlog*Mi*p.T)[0]) - xi
ph=(1-mu)*s**2/4+(1+2*mu)*s/2+(4*mu-1)*s*sig/2+(1-4*mu)*(sig**2+sig)-xi
res['C6 symbol equals phase675 symbol (h=L=1)']=sp.simplify(sym-ph)==0
st,sgt=sp.symbols('st sgt')
comp=(1-mu)/4*(st+ (4*mu-1)*sgt/(1-mu))**2 + 3*(1-4*mu)/(4*(1-mu))*sgt**2-(1-mu)-xi
res['C6 completed square']=sp.simplify(comp-ph.subs({s:st-2,sig:sgt-1}))==0
res['C6 at lam=1/2']=sp.expand(comp.subs(lam,R(1,2)))
res['C6 threshold -(1-mu)']=sp.factor(-(1-mu))
# c_lam for box_{Y,lam}=Casimir - c Z^2
a=R(1,5)-lam; res['C5 c_lam']=sp.factor(a*25/(1+a*20)); 
for k,v in res.items(): print(k,':',v)
