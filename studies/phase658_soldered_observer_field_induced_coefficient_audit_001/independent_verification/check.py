# Main session's separate check (sympy): the sigma-model term for M = 1 - 2 u u^T eta,
# and the two relations among the squared speeds at coefficients (e,0,0,0).
import sympy as sp
eta=sp.diag(1,-1,-1,-1); u=sp.Matrix([1,0,0,0]); d=sp.symbols('d1:4'); du=sp.Matrix([0,*d])
M=sp.eye(4)-2*u*u.T*eta; dM=-2*(du*u.T*eta+u*du.T*eta)
assert sp.simplify((M.inv()*dM*M.inv()*dM).trace()+8*(du.T*eta*du)[0])==0
e=sp.symbols('e'); s2=1/(1-e); s1=(2-e)/(2*(1-e)); s0=(2-e)/((1-e)*(2+e))
assert sp.simplify(2*s1-s2-1)==0 and sp.simplify(s0*(3*s2-1)-s2*(s2+1))==0
c1,c2,c3,c4=sp.symbols('c1:5')
S2=1/(1-c1-c3); S1=(2*c1-c1**2+c3**2)/(2*(c1+c4)*(1-c1-c3)); S0=(c1+c2+c3)*(2-c1-c4)/((c1+c4)*(1-c1-c3)*(2+c1+c3+3*c2))
sub={c1:e,c2:0,c3:0,c4:0}
assert all(sp.simplify(x.subs(sub)-y)==0 for x,y in ((S2,s2),(S1,s1),(S0,s0)))
print("ok")
