import sympy as sp
w,k,m2,K,G=sp.symbols('w k m2 K G')
g=sp.diag(1,-1,-1,-1); xi=sp.Matrix([w,0,0,k]); xu=g*xi; x2=(xi.T*xu)[0]
QA=K*(-x2*g+xu*xu.T)+m2*G*g
print("unitary-gauge massive block det:",sp.factor(QA.det()))
Q5=sp.zeros(5,5); Q5[:4,:4]=QA; Q5[4,4]=m2*G*x2
for i in range(4): Q5[4,i]=Q5[i,4]=m2*G*xu[i]
print("covariant 5x5 block det:",sp.factor(Q5.det())," rank generic:",Q5.rank())
# gauge direction: (A_m, pi) = (xi_m, -1)
v=sp.Matrix([w,0,0,k,-1]); print("gauge vector in kernel:",sp.simplify(Q5*v).T)
Q0=QA.subs(m2,0); print("massless block det:",sp.factor(Q0.det()),"; gauge-reduced (drop A_3, axial-type gauge) det:",sp.factor(Q0[:3,:3].det()))
print("massless: transverse 2x2 block:",sp.factor(Q0[1:3,1:3].det()), "; (A0,A3) block det:",sp.factor(Q0.extract([0,3],[0,3]).det()))
