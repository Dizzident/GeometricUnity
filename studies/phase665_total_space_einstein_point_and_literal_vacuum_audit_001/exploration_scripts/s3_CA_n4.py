#!/usr/bin/env python3
"""x666 C-A at n=4: induced metric of Q = P^T diag(g,s) P in GL(5)/O with tr(Q^-1dQ Q^-1dQ) - mu tr(Q^-1dQ)^2
equals (2/s) g(dx,dx) + G_mu(dg,dg). Exact at random rational points (mu, s symbolic)."""
import sympy as sp, random
random.seed(11)
n=4
xs=sp.symbols('x0:4');gs={}
G=sp.zeros(4,4);gv=[]
for i in range(4):
    for j in range(i,4):
        s_=sp.Symbol('g%d%d'%(i,j));gv.append((s_,i,j));G[i,j]=s_;G[j,i]=s_
s,mu=sp.symbols('s mu')
Pm=sp.eye(5)
for i in range(4):Pm[i,4]=-xs[i]
Q=Pm.T*sp.diag(G,sp.Matrix([[s]]))*Pm
coords=list(xs)+[v[0] for v in gv]
dQ=[Q.diff(c) for c in coords]
out=[]
for trial in range(3):
    while True:
        A=sp.Matrix(4,4,lambda i,j:random.randint(-3,3))
        if A.det()!=0:break
    g0=A.T*sp.diag(1,-1,-1,-1)*A   # Lorentzian
    sub={xs[i]:sp.Rational(random.randint(-5,5),random.randint(1,3)) for i in range(4)}
    sub.update({v[0]:g0[v[1],v[2]] for v in gv})
    Q0=Q.subs(sub);Qi=Q0.inv();d0=[m.subs(sub) for m in dQ]
    W=[Qi*m for m in d0]
    ind=sp.Matrix(14,14,lambda a,b:sp.expand((W[a]*W[b]).trace()-mu*W[a].trace()*W[b].trace()))
    gi=g0.inv();tgt=sp.zeros(14,14)
    tgt[:4,:4]=2*g0/s
    Eb=[]
    for (_,i,j) in gv:
        E_=sp.zeros(4,4);E_[i,j]=1;E_[j,i]=1;Eb.append(gi*E_)
    for a in range(10):
        for b in range(10):
            tgt[4+a,4+b]=(Eb[a]*Eb[b]).trace()-mu*Eb[a].trace()*Eb[b].trace()
    ok=(ind-tgt).applyfunc(sp.simplify)==sp.zeros(14,14)
    line='n=4 point %d: induced == (2/s) g(dx,dx)+G_mu(dg,dg): %s ; (Q^-1)_55 = %s ; det Q/(s det g) = %s'%(trial,ok,sp.simplify(Qi[4,4]),sp.simplify(Q0.det()/(s*g0.det())))
    print(line);out.append(line)
open('out_s3_CA_n4.txt','w').write('\n'.join(out)+'\n')
