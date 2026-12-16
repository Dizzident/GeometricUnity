import numpy as np, sympy as sp, itertools, sys
rng=np.random.default_rng(int(sys.argv[1]) if len(sys.argv)>1 else 0)
mode=sys.argv[2] if len(sys.argv)>2 else 'generic'
lam=0.5; ell=1.0
x=sp.symbols('x0:4')
# section metric jet
g0=sp.eye(4)
if mode=='generic':
    for a in range(4):
        for b in range(a,4):
            p=0
            for c in range(4):
                for d in range(c,4):
                    p+=sp.Rational(int(rng.integers(-3,4)),10)*x[c]*x[d]
                    for e in range(d,4):
                        p+=sp.Rational(int(rng.integers(-3,4)),10)*x[c]*x[d]*x[e]
            g0[a,b]+=p
            if a!=b: g0[b,a]+=p
elif mode=='round':
    K=sp.Rational(3,10)
    r2=sum(xi**2 for xi in x)
    g0=sp.eye(4)*4/(1+K*r2)**2/4   # conformally flat, curvature K, =identity at 0
elif mode=='flat':
    pass
gi=g0.inv()
Gam=[[[sum(gi[e,f]*(sp.diff(g0[f,a],x[c])+sp.diff(g0[f,c],x[a])-sp.diff(g0[a,c],x[f])) for f in range(4))/2 for c in range(4)] for a in range(4)] for e in range(4)]  # Gam[e][a][c]
Gamf=sp.lambdify(x,Gam,'numpy')
# 4D Ricci at 0
def riem4():
    R=np.zeros((4,4,4,4))
    G0=np.array(sp.Matrix(4,16,lambda e,j:Gam[e][j//4][j%4]).subs({xi:0 for xi in x}),float).reshape(4,4,4)
    dG=np.zeros((4,4,4,4))
    for m in range(4):
        dG[:,:,:,m]=np.array(sp.Matrix(4,16,lambda e,j:sp.diff(Gam[e][j//4][j%4],x[m])).subs({xi:0 for xi in x}),float).reshape(4,4,4)
    # R^e_{a m c} = d_m Gam^e_{a c} - d_c Gam^e_{a m} + Gam^e_{m f}Gam^f_{a c} - Gam^e_{c f}Gam^f_{a m}
    R=np.einsum('eacm->eamc',dG)-np.einsum('eamc->eamc',dG)+np.einsum('emf,fac->eamc',G0,G0)-np.einsum('ecf,fam->eamc',G0,G0)
    return R
R4=riem4(); Ric4=np.einsum('eaec->ac',R4); Rs4=np.trace(Ric4)
pairs=[(a,b) for a in range(4) for b in range(a,4)]
def unpack(y):
    xx=y[:4]; g=np.zeros((4,4),dtype=y.dtype)
    for i,(a,b) in enumerate(pairs):
        g[a,b]=y[4+i]; g[b,a]=y[4+i]
    return xx,g
def metric(y):
    xx,g=unpack(y)
    Gm=np.array(Gamf(*xx),dtype=float)  # [e][a][c]
    ginv=np.linalg.inv(g)
    # one-forms Dg_ab = dg_ab - theta_{ab,c} dx^c ; components in basis (dx^c, dg_pair)
    D=np.zeros((4,4,14))
    th=np.einsum('eca,eb->abc',Gm.transpose(0,2,1),g)  # Gam^e_{ca} g_eb
    th=np.einsum('eac,eb->abc',Gm,g); th=th+th.transpose(1,0,2)
    D[:,:,:4]=-th
    for i,(a,b) in enumerate(pairs):
        D[a,b,4+i]+=1
        if a!=b: D[b,a,4+i]+=1
    M=np.einsum('ab,bcA->acA',ginv,D)  # g^-1 Dg
    t1=np.einsum('acA,caB->AB',M,M); tr=np.einsum('aaA->A',M)
    G=ell*(t1-lam*np.outer(tr,tr))
    G[:4,:4]+=g
    return G
y0=np.zeros(14)
for i,(a,b) in enumerate(pairs): y0[4+i]=1.0 if a==b else 0.0
N=14; h=4e-3
def d1(f,i):
    e=np.zeros(N); e[i]=h
    return (8*(f(y0+e)-f(y0-e))-(f(y0+2*e)-f(y0-2*e)))/(12*h)
G0=metric(y0); Gi=np.linalg.inv(G0)
dG=np.zeros((N,N,N))
for i in range(N): dG[:,:,i]=d1(metric,i)
ddG=np.zeros((N,N,N,N))
def f2(i,j):
    ei=np.zeros(N); ei[i]=h; ej=np.zeros(N); ej[j]=h
    if i==j:
        return (-metric(y0+2*ei)+16*metric(y0+ei)-30*G0+16*metric(y0-ei)-metric(y0-2*ei))/(12*h*h)
    # 4th-order mixed
    def c(a,b): return metric(y0+a*ei+b*ej)
    s1=c(1,1)-c(1,-1)-c(-1,1)+c(-1,-1)
    s2=c(2,2)-c(2,-2)-c(-2,2)+c(-2,-2)
    return (16*s1-s2)/(48*h*h)
for i in range(N):
    for j in range(i,N):
        v=f2(i,j); ddG[:,:,i,j]=v; ddG[:,:,j,i]=v
# Christoffel first kind and derivative
Gam1=0.5*(np.einsum('abc->abc',dG).transpose(0,1,2)*0)  # placeholder
# Gamma^A_{BC} = 1/2 G^{AD}(d_B G_DC + d_C G_DB - d_D G_BC)
S=0.5*(np.einsum('DCB->DBC',dG)+np.einsum('DBC->DBC',dG)-np.einsum('BCD->DBC',dG))  # S[D,B,C]
Gm=np.einsum('AD,DBC->ABC',Gi,S)
dS=0.5*(np.einsum('DCBE->DBCE',ddG)+np.einsum('DBCE->DBCE',ddG)-np.einsum('BCDE->DBCE',ddG))
dGi=-np.einsum('AP,PQE,QD->ADE',Gi,dG,Gi)
dGm=np.einsum('ADE,DBC->ABCE',dGi,S)+np.einsum('AD,DBCE->ABCE',Gi,dS)
Riem=np.einsum('ABDC->ABCD',dGm)-dGm+np.einsum('ACF,FBD->ABCD',Gm,Gm)-np.einsum('ADF,FBC->ABCD',Gm,Gm)
Ric=np.einsum('ABAD->BD',Riem)
RicUp=Gi@Ric
np.set_printoptions(precision=6,suppress=True,linewidth=200)
print('mode',mode,'R4 scalar',Rs4)
print('max asym Ric',abs(Ric-Ric.T).max())
print('mixed block max |Ric_HV|',abs(Ric[:4,4:]).max())
print('HH: Ric_Y - Ric_4 =\n',Ric[:4,:4]-Ric4)
ev=np.linalg.eigvals(RicUp[4:,4:]); print('vertical G^-1 Ric eigen',np.sort(ev.real))
print('scalar curvature Y',np.trace(RicUp),' minus R4:',np.trace(RicUp)-Rs4)
