# exact symbolic check of the chain ("Toda-type") reduction on Y_2 = Aff(2)/O(1,1) and Y_3 first stage; Bessel integral
import sympy as sp
from sympy import Rational as R
lam,h,k,kap=sp.symbols('lam h k kappa',real=True)
def LB(metric,coords,f):
    Gi=metric.inv(); dt=sp.simplify(metric.det()); 
    # use det up to sign: sqrt|det| ; work with w = det and operator (1/(2w)) d w ... avoid sqrt: Lf = G^{ab} f_ab + (d_a G^{ab}) f_b + (1/(2w)) w_a G^{ab} f_b
    out=0
    for a,ca in enumerate(coords):
        for b,cb in enumerate(coords):
            out+=Gi[a,b]*sp.diff(f,ca,cb)+sp.diff(Gi[a,b],ca)*sp.diff(f,cb)+sp.diff(dt,ca)/(2*dt)*Gi[a,b]*sp.diff(f,cb)
    return sp.simplify(out)
def Ymetric(n):
    d=sp.symbols('d1:%d'%(n+1)); pairs=[(i,j) for i in range(n) for j in range(i+1,n)]
    nv=sp.symbols(' '.join('n%d%d'%(i+1,j+1) for i,j in pairs)); 
    if len(pairs)==1: nv=(nv,)
    b=sp.symbols('b1:%d'%(n+1))
    N=sp.eye(n)
    for (i,j),v in zip(pairs,nv): N[i,j]=v
    gam=N*sp.diag(*d)*N.T; gi=gam.inv()
    coords=list(d)+list(nv)+list(b); m=len(coords)
    D=[gi*gam.diff(c) for c in coords]
    M=sp.zeros(m,m)
    for a in range(m):
        for bb in range(m):
            v=(D[a]*D[bb]).trace()-lam*D[a].trace()*D[bb].trace()
            if a>=m-n and bb>=m-n: v+=h*gi[a-(m-n),bb-(m-n)]
            M[a,bb]=sp.simplify(v)
    return M,coords,d,nv,b,gam
# ---- n=2
M,coords,d,nv,b,gam=Ymetric(2)
t1,t2=sp.symbols('t1 t2',real=True)
phi=sp.Function('phi')
f=sp.exp(sp.I*k*b[1]+sp.I*kap*nv[0])*phi(sp.log(d[0]),sp.log(d[1]))   # chamber d1,d2>0 formal; signs enter via d1/d2 and d2
L=LB(M,coords,f)
L=sp.simplify((L/sp.exp(sp.I*k*b[1]+sp.I*kap*nv[0])).subs({d[0]:sp.exp(t1),d[1]:sp.exp(t2)}).doit())
P=sp.Function('P')(t1,t2)
n=2; mu1=lam/(1-n*lam); Gi=sp.eye(2)+mu1*sp.ones(2,2); rho=sp.Matrix([[-1,0]])  # rho_Y=(1/2)sum_{i<j<=3}(t_j-t_i), t3=0
tt=[t1,t2]
exp_=sum(Gi[a,c]*sp.diff(P,tt[a],tt[c]) for a in range(2) for c in range(2))+sum(rho[a]*Gi[a,c]*sp.diff(P,tt[c]) for a in range(2) for c in range(2)) \
     - R(1,2)*kap**2*sp.exp(t1-t2)*P - k**2*sp.exp(t2)/h*P
Lsub=L.replace(lambda e: isinstance(e,sp.Subs), lambda e: e.doit())
# compare by plugging test function
test=sp.exp(3*t1-2*t2)+t1**2*t2+sp.sin(t1+2*t2)
def plug(expr,fn):
    return sp.simplify(expr.subs(P,fn).doit())
f2=sp.exp(sp.I*k*b[1]+sp.I*kap*nv[0])*test.subs({t1:sp.log(d[0]),t2:sp.log(d[1])})
L2=sp.simplify((LB(M,coords,f2)/sp.exp(sp.I*k*b[1]+sp.I*kap*nv[0])).subs({d[0]:sp.exp(t1),d[1]:sp.exp(t2)}))
print('Y_2 chain operator check (test function):', sp.simplify(L2-plug(exp_,test))==0)
# ---- Bessel integrals (exact, symbolic nu)
nu,z=sp.symbols('nu z',positive=True)
try:
    I=sp.integrate(sp.besselj(nu,z)**2/z,(z,0,sp.oo),conds='none')
    print('int_0^oo J_nu^2 dz/z =',sp.simplify(I))
except Exception as e: print('bessel symbolic failed',e)
for v in [R(1,2),1,R(3,2),2]:
    try: print(v, sp.simplify(sp.integrate(sp.besselj(v,z)**2/z,(z,0,sp.oo))))
    except Exception as e: print(v,'failed',e)
import mpmath as mp
mp.mp.dps=20
for v in [0.5,1.0,2.0,0.3]:
    val=mp.quadosc(lambda x: mp.besselj(v,x)**2/x,[0,mp.inf],omega=2)
    print('FLOAT cross-check nu=%s: %s vs 1/(2nu)=%s'%(v,val,1/(2*v)))
