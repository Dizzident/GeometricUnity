#!/usr/bin/env python3
"""x666 item 1: n=2 warm-up. Exact (sympy) coordinate computation on the 5-dim total space.
coords (x1,x2,a,b,c), g=[[a,b],[b,c]] (Lorentzian: ac-b^2<0).
g_tot = g_ij dx^i dx^j + L*( tr(g^-1 dg g^-1 dg) - lam tr(g^-1 dg)^2 )."""
import sympy as sp, itertools, sys, time
t0=time.time()
x1,x2,a,b,c=sp.symbols('x1 x2 a b c',real=True)
lam,L,s,mu=sp.symbols('lam L s mu')
X=[x1,x2,a,b,c]; n=5
g=sp.Matrix([[a,b],[b,c]]); gi=g.inv()
def gtot(lam_,L_):
    M=sp.zeros(5,5)
    M[:2,:2]=g
    E=[sp.Matrix([[1,0],[0,0]]),sp.Matrix([[0,1],[1,0]]),sp.Matrix([[0,0],[0,1]])]
    for i in range(3):
        for j in range(3):
            M[2+i,2+j]=sp.simplify(L_*((gi*E[i]*gi*E[j]).trace()-lam_*(gi*E[i]).trace()*(gi*E[j]).trace()))
    return M
def curvature(M):
    Mi=M.inv().applyfunc(sp.cancel)
    Gam=[[[sp.cancel(sum(Mi[k,l]*(sp.diff(M[l,i],X[j])+sp.diff(M[l,j],X[i])-sp.diff(M[i,j],X[l])) for l in range(n))/2)
           for j in range(n)] for i in range(n)] for k in range(n)]  # Gam[k][i][j]
    def R(k,l,i,j): # R^k_{l i j}
        e=sp.diff(Gam[k][l][j],X[i])-sp.diff(Gam[k][l][i],X[j])
        e+=sum(Gam[k][i][m]*Gam[m][l][j]-Gam[k][j][m]*Gam[m][l][i] for m in range(n))
        return sp.cancel(e)
    Rm=[[[[R(k,l,i,j) for j in range(n)] for i in range(n)] for l in range(n)] for k in range(n)]
    Ric=sp.Matrix(n,n,lambda l,j: sp.cancel(sum(Rm[i][l][i][j] for i in range(n))))
    return Gam,Rm,Ric,Mi
out=[]
def P(*a_):
    s_=' '.join(str(z) for z in a_); print(s_); out.append(s_); sys.stdout.flush()

# ---------- C-A at n=2: hypersurface embedding
xv=sp.Matrix([x1,x2])
Pm=sp.Matrix([[1,0,-x1],[0,1,-x2],[0,0,1]])
D=sp.diag(g,sp.Matrix([[s]]))
Q=(Pm.T*D*Pm).applyfunc(sp.expand)
# check Q(y,t)=g(y-xt,y-xt)+s t^2
y1,y2,t=sp.symbols('y1 y2 t'); v=sp.Matrix([y1,y2,t]); w=sp.Matrix([y1-x1*t,y2-x2*t])
P('C-A: Q matches g(y-xt,y-xt)+s t^2:', sp.expand((v.T*Q*v)[0]-(w.T*g*w)[0]-s*t**2)==0)
Qi=Q.inv().applyfunc(sp.cancel)
P('C-A: (Q^-1)_33 =', sp.cancel(Qi[2,2]), ' det Q =', sp.factor(Q.det()))
dQ=[Q.diff(z) for z in X]
ind=sp.Matrix(5,5,lambda i,j: sp.cancel((Qi*dQ[i]*Qi*dQ[j]).trace()-mu*(Qi*dQ[i]).trace()*(Qi*dQ[j]).trace()))
target=gtot(mu,1); target[:2,:2]=(2/s)*g
P('C-A: induced metric == (2/s) g(dx,dx) + G_mu(dg,dg):', (ind-target).applyfunc(sp.cancel)==sp.zeros(5,5))

# ---------- curvature, symbolic lam, L
M=gtot(lam,L)
Gam,Rm,Ric,Mi=curvature(M)
P('time after curvature %.1fs'%(time.time()-t0))
Rs=sp.cancel(sum(Mi[i,j]*Ric[i,j] for i in range(n) for j in range(n)))
P('scalar curvature R(lam,L) =', sp.factor(Rs))
# phase652 general-n formula
nn=2; cc=lam/(1-nn*lam)
C652=sp.Rational(nn*(nn-1),4)*(sp.Rational(1,2)-cc)-sp.Rational(nn*(nn-1)*(nn+2),8)-(sp.Rational(nn*(nn+1),2)+cc*nn)/2
P('phase652 C(lam) at n=2 =', sp.factor(C652), ' ; R*L - C =', sp.cancel(Rs*L-C652))
TF=(Ric-Rs/5*M).applyfunc(sp.cancel)
P('Ricci (general point):');
for i in range(n):
    for j in range(i,n):
        if Ric[i,j]!=0: P('  Ric[%d,%d] ='%(i,j), sp.factor(Ric[i,j]))
num=set()
for i in range(n):
    for j in range(n):
        e=sp.factor(TF[i,j])
        if e!=0: num.add(sp.factor(sp.numer(e)))
P('numerators of trace-free Ricci components:', num)
sol=sp.solve([sp.numer(sp.together(TF[i,j])) for i in range(n) for j in range(n) if TF[i,j]!=0],[lam],dict=True)
P('Einstein locus solve in lam (L generic):', sol)
# Ricci at point g=diag(1,-1) as blocks
pt={a:1,b:0,c:-1}
P('Ric at g=diag(1,-1):', Ric.subs(pt).applyfunc(sp.factor))
P('g_tot at g=diag(1,-1):', M.subs(pt))
# Ric in the form r_H g_H + alpha tr(SS') + beta trS trS'
P('Ric_H / g_H =', sp.factor(Ric[0,0]/M[0,0]))

# ---------- Einstein point
lam0=sp.Rational(1,3)
Ric0=Ric.subs(lam,lam0).applyfunc(sp.cancel); M0=M.subs(lam,lam0)
P('lam=1/3: Ric + (3/(4L)) g == 0:', (Ric0+sp.Rational(3,4)/L*M0).applyfunc(sp.cancel)==sp.zeros(5,5), ' R =', sp.cancel(Rs.subs(lam,lam0)))
# parallel curvature at lam=1/3 (L=1) and non-parallel elsewhere
def nablaR_zero(lamv,Lv):
    sub={lam:lamv,L:Lv}
    G_=[[[Gam[k][i][j].subs(sub) for j in range(n)] for i in range(n)] for k in range(n)]
    R_=[[[[Rm[k][l][i][j].subs(sub) for j in range(n)] for i in range(n)] for l in range(n)] for k in range(n)]
    nz=0
    for m in range(n):
        for k,l,i,j in itertools.product(range(n),repeat=4):
            if i>=j: continue
            e=sp.diff(R_[k][l][i][j],X[m])
            e+=sum(G_[k][m][p]*R_[p][l][i][j]-G_[p][m][l]*R_[k][p][i][j]-G_[p][m][i]*R_[k][l][p][j]-G_[p][m][j]*R_[k][l][i][p] for p in range(n))
            if sp.cancel(e)!=0: nz+=1
    return nz
P('lam=1/3, L=1: number of nonzero components of nabla Riem:', nablaR_zero(lam0,1))
P('lam=1/3, L=-1: number of nonzero components of nabla Riem:', nablaR_zero(lam0,-1))
P('lam=0, L=1: number of nonzero components of nabla Riem:', nablaR_zero(0,1))
P('lam=1/2, L=1: number of nonzero components of nabla Riem:', nablaR_zero(sp.Rational(1,2),1))
P('time %.1fs'%(time.time()-t0))

# ---------- Killing fields: explicit sl(3) action.  delta Q = A^T Q + Q A + m Q, m fixed by (Q^-1)_33 const.
# then read off (delta x, delta g) and test the Killing equation for g_tot(lam,L=s/2).
def lie_derivative_metric(V,Mx):
    Lm=sp.zeros(5,5)
    for i in range(5):
        for j in range(5):
            e=sum(V[k]*sp.diff(Mx[i,j],X[k]) for k in range(5))+sum(Mx[k,j]*sp.diff(V[k],X[i])+Mx[i,k]*sp.diff(V[k],X[j]) for k in range(5))
            Lm[i,j]=sp.cancel(e)
    return Lm
JQ=sp.Matrix([[sp.diff(Q[i,j],z) for z in X] for (i,j) in [(0,0),(0,1),(1,1),(0,2),(1,2),(2,2)]])  # 6x5
fields=[]
for i in range(3):
    for j in range(3):
        A=sp.zeros(3,3); A[i,j]=1
        dq=A.T*Q+Q*A
        # (Q^-1)_33 variation under dq: -(Qi dq Qi)_33 ; under mQ: -m Qi_33
        m_=sp.cancel(-(Qi*dq*Qi)[2,2]/Qi[2,2])
        dq=(dq+m_*Q).applyfunc(sp.cancel)
        rhs=sp.Matrix([dq[0,0],dq[0,1],dq[1,1],dq[0,2],dq[1,2],dq[2,2]])
        V=sp.symbols('v0:5')
        solv=sp.solve(list(JQ*sp.Matrix(V)-rhs),V,dict=True)
        assert len(solv)==1
        fields.append(((i,j),[sp.cancel(solv[0][vv]) for vv in V]))
import sympy
# rank of span (trace generator gives zero field)
def killing_count(lamv):
    Mx=M.subs({lam:lamv,L:s/2})
    kill=[]
    for (ij,V) in fields:
        Lm=lie_derivative_metric(V,Mx)
        kill.append(Lm==sp.zeros(5,5))
    return kill
k13=killing_count(lam0)
P('lam=1/3 (L=s/2): projected gl(3) generators that are Killing:', k13)
k0=killing_count(sp.Integer(0))
P('lam=0   (L=s/2): projected gl(3) generators that are Killing:', k0)
for (ij,V) in fields: P('  field',ij,':',V)
# linear independence over R of the 9 fields (as functions): evaluate at several points
import random
random.seed(1)
pts=[dict(zip([x1,x2,a,b,c,s],[random.randint(-3,3),random.randint(-3,3),random.randint(1,4),random.randint(-2,2),-random.randint(1,4),1])) for _ in range(8)]
big=sp.Matrix([[V[k].subs(p_) for p_ in pts for k in range(5)] for (ij,V) in fields])
P('dimension of span of the 9 projected gl(3) fields:', big.rank(), '(expect 8 = sl(3))')
open('/tmp/claude-1000/s/072839315055/scratchpad/x666/out_s1_n2.txt','w').write('\n'.join(out)+'\n')
P('done %.1fs'%(time.time()-t0))
