import sympy as sp, random
random.seed(2); R=sp.Rational
eta = sp.diag(-1,1,1,1)
def rnd(n,m): return sp.Matrix(n,m,lambda i,j: R(random.randint(-5,5),random.randint(1,4)))
def lorentz():
    A = rnd(4,4); A = A - A.T          # antisym (lower-lower); generator L = eta^-1 A ; Cayley transform is exactly Lorentz
    L = eta.inv()*A
    return (sp.eye(4)-L).inv()*(sp.eye(4)+L)
def scal(e,u,X,F):
    # e[I,mu]; u[I]; X[mu,I] (stored X[I,mu]); F[I,J,mu,nu] as dict of matrices
    ei = e.inv()            # ei[mu,I]
    g = e.T*eta*e; gi = g.inv()
    K1 = sum(gi[m,n]*(X[:,m].T*eta*X[:,n])[0] for m in range(4) for n in range(4))
    div = sum(ei[m,I]*X[I,m] for m in range(4) for I in range(4))
    K2 = div**2
    Y = ei*X                # Y[mu,nu] = e^mu_I X^I_nu
    K3 = (Y*Y).trace()
    um = ei*u; a = X*um
    K4 = (a.T*eta*a)[0]
    EH = sum(ei[m,I]*ei[n,J]*F[(I,J)][m,n] for I in range(4) for J in range(4) for m in range(4) for n in range(4))
    return [K1,K2,K3,K4,EH]
def transform(L, u,X,F):
    Fn = {(I,J): sum((L[I,K]*L[J,M]*F[(K,M)] for K in range(4) for M in range(4)), sp.zeros(4,4)) for I in range(4) for J in range(4)}
    return L*u, L*X, Fn
for trial in range(4):
    e = sp.eye(4)+rnd(4,4)/7
    u = sp.Matrix([R(5,3),R(4,3),0,0]); u = lorentz()*u
    X = rnd(4,4); X = X - u*(u.T*eta*X)/(u.T*eta*u)[0]   # u.X = 0
    F={}
    for I in range(4):
        for J in range(I,4):
            A = rnd(4,4); A = A-A.T
            F[(I,J)] = A if I!=J else sp.zeros(4,4); F[(J,I)] = -F[(I,J)]
    L = lorentz(); assert (L.T*eta*L - eta).is_zero_matrix
    s0 = scal(e,u,X,F)
    u2,X2,F2 = transform(L,u,X,F)
    both = scal(L*e,u2,X2,F2); only_int = scal(e,u2,X2,F2); only_fr = scal(L*e,u,X,F)
    print('simultaneous inv [K1,K2,K3,K4,eeF]:',[sp.simplify(a-b)==0 for a,b in zip(s0,both)], '| (u,X,F) only:',[sp.simplify(a-b)==0 for a,b in zip(s0,only_int)], '| frame only:',[sp.simplify(a-b)==0 for a,b in zip(s0,only_fr)])
