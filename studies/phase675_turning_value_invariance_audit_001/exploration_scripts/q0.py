import sys, pickle, sympy as sp
from fractions import Fraction as Fr
sys.path.insert(0,'/tmp/claude-1000/s/072839315055/scratchpad/x675')
d=pickle.load(open('/tmp/claude-1000/s/072839315055/scratchpad/x675/blocks_S.pkl','rb')); bl=d['blocks']
b=bl[Fr(9,2)]
def M(X): return sp.Matrix(X.shape[0],X.shape[1],lambda i,j: sp.Rational(Fr(X[i,j]).numerator,Fr(X[i,j]).denominator))
A=M(b['A_nu']); AI=M(b['A_I']); B=M(b['B']); K=M(b['K0'])
s,sg,y=sp.symbols('s sg y')
Kt=K-2*A+AI
P=sp.factor((s*A+sg*AI+y*B+Kt).det(method='berkowitz'))
print('j=9/2  P(s~,sig~,y) =',P)
print('sig~=0:',sp.factor(P.subs(sg,0)))
print(b.keys())
