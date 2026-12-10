# 4D vector-spinor quadratic forms, exact (sympy, Gaussian rationals). Metric (+,-,-,-), chiral gammas.
import sympy as sp
from sympy import I, Matrix, eye, zeros, Rational as R
s0=eye(2); s1=Matrix([[0,1],[1,0]]); s2=Matrix([[0,-I],[I,0]]); s3=Matrix([[1,0],[0,-1]])
def blk(a,b,c,d): return Matrix(sp.BlockMatrix([[a,b],[c,d]]))
Z2=zeros(2)
g=[blk(Z2,s0,s0,Z2)]+[blk(Z2,s,-s,Z2) for s in (s1,s2,s3)]   # gamma^mu
eta=sp.diag(1,-1,-1,-1)
gl=[eta[m,m]*g[m] for m in range(4)]                           # gamma_mu
g5=I*g[0]*g[1]*g[2]*g[3]
PR=(eye(4)+g5)/2; PL=(eye(4)-g5)/2
assert g5==sp.diag(-1,-1,1,1)
E,k=sp.symbols('E k',real=True)
pup=[E,0,0,k]                      # p^mu
pslash=sum((pup[m]*gl[m] for m in range(4)),zeros(4))
class Sys:
    """fields: Psi_mu (16 comps, lower index) then n extra 4-spinors. Extractors are 4 x Ntot matrices."""
    def __init__(self,nextra):
        self.n=16+4*nextra; self.K=zeros(self.n); self.nextra=nextra
    def psi(self,mu,P):            # P Psi_mu (lower)
        X=zeros(4,self.n); X[:,4*mu:4*mu+4]=P; return X
    def ex(self,i,P):
        X=zeros(4,self.n); X[:,16+4*i:20+4*i]=P; return X
    def tr(self,P):                # gamma^mu P Psi_mu  (chirality opposite to P)
        return sum((g[m]*self.psi(m,P) for m in range(4)),zeros(4,self.n))
    def hat(self,mu,P):            # psihat_mu = psi_mu - gamma_mu gamma.psi/4
        return self.psi(mu,P)-gl[mu]*self.tr(P)/4
    def div(self,P,hat=True):      # p^mu psi(hat)_mu
        f=self.hat if hat else self.psi
        return sum((pup[m]*f(m,P) for m in range(4)),zeros(4,self.n))
    def add(self,c,X,Mid,Y):       # c Xbar Mid Y + h.c.   (use c/2 for a real diagonal word)
        W=X.H*g[0]*Mid*Y
        self.K+= c*W+(c*W).H
    def add_real(self,c,X,Mid,Y):  # real coefficient, word already Hermitian
        W=X.H*g[0]*Mid*Y; assert (W-W.H).applyfunc(sp.expand)==zeros(self.n), "word not hermitian"
        self.K+= c*W
    def vv(self,c,P,Q,Mid,hat=True):   # c * sum eta^{mu nu} psibar^P_mu Mid psi^Q_nu  (+h.c. if P!=Q)
        f=self.hat if hat else self.psi
        for m in range(4):
            if P==Q: self.add_real(c*eta[m,m],f(m,P),Mid,f(m,Q))
            else: self.add(c*eta[m,m],f(m,P),Mid,f(m,Q))
    def reduce(self):
        K=self.K.applyfunc(sp.expand)
        keep=[i for i in range(self.n) if any(K[i,j]!=0 for j in range(self.n))]
        self.keep=keep
        return K.extract(keep,keep)
    def Jz(self):
        Jv=Matrix([[0,0,0,0],[0,0,-I,0],[0,I,0,0],[0,0,0,0]])
        Sg=sp.diag(R(1,2),-R(1,2),R(1,2),-R(1,2))
        J=sp.kronecker_product(Jv,eye(4))+sp.kronecker_product(eye(4),Sg)
        J=sp.diag(J,*[Sg]*self.nextra)
        return J
    def blocks(self):
        K=self.reduce(); J=self.Jz().extract(self.keep,self.keep)
        assert (J*K-K*J).applyfunc(sp.expand)==zeros(len(self.keep)), "not rotation invariant"
        out={}
        for h in (R(3,2),R(1,2),-R(1,2),-R(3,2)):
            ns=(J-h*eye(len(self.keep))).nullspace()
            if not ns: continue
            V=Matrix.hstack(*ns)
            Kb=(V.H*K*V).applyfunc(sp.expand)
            # remove ABSENT combinations: constant vectors n with K(E,k) n = 0 identically (not gauge directions, which are p-dependent)
            st=Matrix.vstack(Kb.diff(E),Kb.diff(k),Kb.subs({E:0,k:0}))
            ns=st.nullspace()
            if ns:
                Nn=Matrix.hstack(*ns); W=Matrix.hstack(*Nn.H.nullspace()) if Nn.shape[1]<Kb.shape[0] else None
                self.absent=getattr(self,'absent',0)+len(ns)
                if W is None: continue
                Kb=(W.H*Kb*W).applyfunc(sp.expand)
            out[h]=Kb
        self.dimtot=sum(b.shape[0] for b in out.values())
        return out

def gauss_det(Km):
    d=sp.expand(Km.det(method='berkowitz'))
    assert sp.im(d)==0 or sp.expand(sp.im(d))==0
    return sp.expand(sp.re(d)) if d.has(I) else d

def analyse(Km,kval,verbose=False):
    """Health analysis of Hermitian pencil block Km(E) at k=kval (all params numeric rational).
    returns dict(regular, roots=[(desc, m2, mult, kerdim, sign)], healthy)"""
    Kk=Km.subs(k,kval).applyfunc(sp.expand); n=Kk.shape[0]
    # det(E) and tr adj K(E): exact polynomial interpolation from n+2 rational sample points (entries linear in E)
    from sympy.polys.polyfuncs import interpolate
    pts=[sp.Integer(j) for j in range(-(n//2)-1,n-(n//2)+1)]
    dv=[];tv=[]
    for e0 in pts:
        Kn=Kk.subs(E,e0); dd=sp.expand(Kn.det(method='bareiss')); assert sp.im(dd)==0
        ta=sum(sp.expand(Kn.minor_submatrix(i,i).det(method='bareiss')) for i in range(n)); assert sp.im(ta)==0
        dv.append(sp.re(dd)); tv.append(sp.re(ta))
    det=sp.Poly(interpolate(list(zip(pts,dv)),E),E,domain='QQ')
    tradj=sp.Poly(interpolate(list(zip(pts,tv)),E),E,domain='QQ')
    assert det.degree()<=n and tradj.degree()<=n-1
    A=Kk.diff(E)
    res=dict(regular=not det.is_zero,roots=[],healthy=True,deg=None)
    if det.is_zero: res['healthy']=False; return res
    res['deg']=det.degree()
    if det.degree()==0: return res
    q=sp.Poly(det.diff(E)*tradj,E,domain='QQ')
    _,facs=det.factor_list()
    for f,mult in facs:
        if f.degree()==1:
            E0=-f.TC()/f.LC()
            ns=Kk.subs(E,E0).nullspace()
            N=Matrix.hstack(*ns); Gm=(N.H*A*N).applyfunc(sp.nsimplify)
            Gm=(Gm+Gm.H)/2
            pd=all(sp.re(sp.expand(Gm[:i,:i].det()))>0 for i in range(1,Gm.shape[0]+1))
            nd=all(sp.re(sp.expand((-Gm)[:i,:i].det()))>0 for i in range(1,Gm.shape[0]+1))
            sign='+' if pd else ('-' if nd else 'indef/deg')
            m2=E0**2-kval**2
            ok=(len(ns)==mult) and pd and m2>=0
            res['roots'].append((str(E0),m2,mult,len(ns),sign)); res['healthy']&=ok
        else:
            nreal=f.count_roots()
            inside=f.count_roots(-kval,kval) if nreal else 0
            # boundary roots +-k would be rational -> linear factors; so 'inside' open/closed is immaterial
            if nreal<f.degree() or inside>0 or mult>1:
                res['roots'].append((str(f.as_expr()),None,mult,None,'complex' if nreal<f.degree() else ('tachyonic' if inside else 'multiple-irrational')))
                res['healthy']=False; continue
            for (a,b),_m in f.intervals():
                while True:
                    if a==b: break
                    if q.count_roots(a,b)==0 and q.eval(a)!=0: break
                    (a,b),=[iv for iv,_ in sp.Poly(f,E).intervals(eps=(b-a)/1000) if iv[0]>=a and iv[1]<=b][:1]
                sgn=q.eval(a)
                # m^2 exact if f = E^2 - c
                m2=None
                if f.degree()==2 and f.coeff_monomial(E)==0: m2=-f.TC()/f.LC()-kval**2
                res['roots'].append((f"root of {f.as_expr()} in [{sp.N(a,8)}]",m2,1,1,'+' if sgn>0 else '-'))
                res['healthy']&=(sgn>0)
    return res
