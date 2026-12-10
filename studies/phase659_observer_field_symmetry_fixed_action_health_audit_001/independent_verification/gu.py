"""Independent quadratic model: first-order gravity + Lorentz gauge-kinetic + observer field.
MY conventions: signature (-,+,+,+) on both index types. Fields about e=1, omega=0, u=(1,0,0,0):
 h[I][mu] (16)  e^I_mu = delta + h ; omega[mu][I][J] upper IJ antisym (24) ; v^i (3), v^0=0 (eta_IJ u^I u^J=-1).
 D_mu u^I = d_mu u^I + omega_mu^I_J u^J ; R = d omega + omega omega.
L = E * e e^mu_I e^nu_J R_mu nu^{IJ} + H * e e^mu_I e^nu_J (*R)^{IJ}
    -1/4 sum_{A=(I<J)} a_A F^A_mn F^A^mn  - (1/2) a_x sum_i F^{0i}_mn F^{jk mn} eps_ijk/..(pairs 01-23, 02-31, 03-12)
    + E*( -c1 K1 - c2 K2 - c3 K3 + c4 K4 ),  K1 = g^{mn} eta_IJ X X, K2=(X_mu^mu)^2, K3 = X_mu^nu X_nu^mu, K4 = eta(X_0,X_0)
 (K4 sign: my eta(a,a)=+|a|^2 = -(study's K4), so +c4 here == -c4 K4 in (+,-,-,-)).
Fourier: fields ~ exp(i p.x), p_mu = (-w,0,0,k).   S = 1/2 phi^dagger M(p) phi.
"""
import numpy as np, sympy as sp, itertools, pickle, os
NF = 43; NJ = NF*5
eta = [-1, 1, 1, 1]
pairs = [(0,1),(0,2),(0,3),(1,2),(1,3),(2,3)]
pidx = {p:i for i,p in enumerate(pairs)}

def Z(): return np.zeros(NJ, dtype=object)
def fh(I,mu,d=None):
    l = Z(); l[(0 if d is None else NF*(1+d)) + I*4+mu] = 1; return l
def fw(mu,I,J,d=None):
    l = Z()
    if I == J: return l
    s = 1
    if I > J: I,J = J,I; s = -1
    l[(0 if d is None else NF*(1+d)) + 16 + mu*6 + pidx[(I,J)]] = s; return l
def fv(I,d=None):
    l = Z()
    if I == 0: return l
    l[(0 if d is None else NF*(1+d)) + 40 + I-1] = 1; return l

def addprod(Q, l1, l2, c=1):
    # L2 += c * l1*l2  ; Q = Hessian
    i1 = np.nonzero(l1)[0]; i2 = np.nonzero(l2)[0]
    for a in i1:
        for b in i2:
            x = c*l1[a]*l2[b]
            Q[a,b] += x; Q[b,a] += x

def lc(i,j,k,l):
    return int(sp.LeviCivita(i,j,k,l))

def build():
    R4 = range(4)
    Qs = {n: np.zeros((NJ,NJ), dtype=object) for n in ['E','H','ar','ab','ax','c1','c2','c3','c4']}
    for n in Qs: Qs[n][:,:] = 0
    trh = sum((fh(I,I) for I in R4), Z())
    # first-order of e e^mu_I e^nu_J
    def A1(mu,nu,I,J):
        l = Z()
        if mu==I and nu==J: l = l + trh
        if nu==J: l = l - fh(mu,I)      # delta e^mu_I = -h^mu_I  (internal=mu, coord=I)
        if mu==I: l = l - fh(nu,J)
        return l
    def R1(mu,nu,I,J):
        return fw(nu,I,J,d=mu) - fw(mu,I,J,d=nu)
    # quadratic part of R_{mu nu}^{IJ}: w_mu^I_K w_nu^{KJ} - w_nu^I_K w_mu^{KJ}; w^I_K = w^{IK} eta_KK
    def addR2(Q, mu,nu,I,J,c):
        for K in R4:
            addprod(Q, fw(mu,I,K), fw(nu,K,J), c*eta[K])
            addprod(Q, fw(nu,I,K), fw(mu,K,J), -c*eta[K])
    for mu,nu,I,J in itertools.product(R4,repeat=4):
        if I==J or mu==nu: continue
        a1 = A1(mu,nu,I,J)
        if a1.any():
            addprod(Qs['E'], a1, R1(mu,nu,I,J))
        if mu==I and nu==J:
            addR2(Qs['E'], mu,nu,I,J,1)
        # Holst: (*R)^{IJ} = 1/2 eps^{IJ}_{KL} R^{KL} = 1/2 eta_II eta_JJ eps_{IJKL} R^{KL}
        for K,L in itertools.product(R4,repeat=2):
            e = lc(I,J,K,L)
            if e == 0: continue
            c = sp.Rational(1,2)*eta[I]*eta[J]*e
            if a1.any():
                addprod(Qs['H'], a1, R1(mu,nu,K,L), c)
            if mu==I and nu==J:
                addR2(Qs['H'], mu,nu,K,L,c)
    # gauge kinetic
    def F(mu,nu,I,J): return R1(mu,nu,I,J)
    for mu,nu in itertools.product(R4,repeat=2):
        if mu==nu: continue
        g = eta[mu]*eta[nu]
        for (I,J) in pairs:
            n = 'ab' if I==0 else 'ar'
            f = F(mu,nu,I,J)
            addprod(Qs[n], f, f, sp.Rational(-1,4)*g)
        for (b,r,s) in [((0,1),(2,3),1),((0,2),(1,3),-1),((0,3),(1,2),1)]:
            addprod(Qs['ax'], F(mu,nu,*b), F(mu,nu,*r), sp.Rational(-1,2)*g*s)
    # observer field: X[mu][I] = d_mu v^I + w_mu^{I0} eta_00
    def X(mu,I):
        return fv(I,d=mu) + eta[0]*fw(mu,I,0)
    for mu in R4:
        for I in R4:
            addprod(Qs['c1'], X(mu,I), X(mu,I), -eta[mu]*eta[I])
    div = sum((X(m,m) for m in R4), Z())
    addprod(Qs['c2'], div, div, -1)
    for mu,nu in itertools.product(R4,repeat=2):
        addprod(Qs['c3'], X(mu,nu), X(nu,mu), -1)
    for I in R4:
        addprod(Qs['c4'], X(0,I), X(0,I), +eta[I])
    return Qs

w,k = sp.symbols('w k', real=True)
def fourier(Q, p=None):
    if p is None: p = [-w,0,0,k]
    A = sp.Matrix(Q[:NF,:NF])
    M = sp.Matrix(A)
    for mu in range(4):
        if p[mu] == 0: continue
        B = sp.Matrix(Q[:NF, NF*(1+mu):NF*(2+mu)])
        M += sp.I*p[mu]*(B - B.T)
        for nu in range(4):
            if p[nu] == 0: continue
            C = sp.Matrix(Q[NF*(1+mu):NF*(2+mu), NF*(1+nu):NF*(2+nu)])
            M += p[mu]*p[nu]*C
    return M.applyfunc(sp.expand)

def gauge_vectors(p=None):
    """columns: 4 diffeos, 6 local Lorentz (phi-space vectors, functions of p)."""
    if p is None: p = [-w,0,0,k]
    cols = []
    for I in range(4):   # delta h^I_mu = d_mu xi^I
        c = sp.zeros(NF,1)
        for mu in range(4): c[I*4+mu] = sp.I*p[mu]
        cols.append(c)
    for (I,J) in pairs:  # lambda^{IJ}=1=-lambda^{JI}; delta h^I_mu = lambda^I_mu = lambda^{I mu} eta_mu ; delta w_mu^{IJ} = -d_mu lambda^{IJ}; delta v^i = lambda^i_0
        c = sp.zeros(NF,1)
        c[I*4+J] += eta[J]; c[J*4+I] += -eta[I]
        for mu in range(4): c[16+mu*6+pidx[(I,J)]] = -sp.I*p[mu]
        # delta v^K = lambda^{K0} eta_00
        if I == 0: c[40+J-1] += 1  # lambda^{J0} = -1 -> delta v^J = lambda^{J0}*eta_00 = (-1)(-1)=+1
        cols.append(c)
    return sp.Matrix.hstack(*cols)

def rotgen(ax_=(1,2)):
    """Generator of rotation about z on field space (real 43x43)."""
    G = sp.zeros(4,4); G[ax_[0],ax_[1]] = -1; G[ax_[1],ax_[0]] = 1
    J = sp.zeros(NF,NF)
    for I in range(4):
        for mu in range(4):
            a = I*4+mu
            for K in range(4):
                if G[I,K] != 0: J[a, K*4+mu] += G[I,K]
                if G[mu,K] != 0: J[a, I*4+K] += G[mu,K]
    def widx(mu,I,J_):
        if I==J_: return None,0
        if I<J_: return 16+mu*6+pidx[(I,J_)],1
        return 16+mu*6+pidx[(J_,I)],-1
    for mu in range(4):
        for (I,J_) in pairs:
            a = 16+mu*6+pidx[(I,J_)]
            for K in range(4):
                if G[mu,K]!=0: J[a, 16+K*6+pidx[(I,J_)]] += G[mu,K]
                if G[I,K]!=0:
                    b,s = widx(mu,K,J_)
                    if b is not None: J[a,b] += s*G[I,K]
                if G[J_,K]!=0:
                    b,s = widx(mu,I,K)
                    if b is not None: J[a,b] += s*G[J_,K]
    for i in range(1,4):
        for K in range(1,4):
            if G[i,K]!=0: J[40+i-1, 40+K-1] += G[i,K]
    return J

def load():
    fn = os.path.join(os.path.dirname(__file__), 'mats.pkl')
    if os.path.exists(fn):
        return pickle.load(open(fn,'rb'))
    Qs = build()
    Ms = {n: fourier(Q) for n,Q in Qs.items()}
    pickle.dump(Ms, open(fn,'wb'))
    return Ms

if __name__ == '__main__':
    Ms = load()
    G = gauge_vectors()
    for n,M in Ms.items():
        herm = (M - M.H).applyfunc(sp.expand).is_zero_matrix
        r = (M*G).applyfunc(sp.expand)
        print(n, 'hermitian', herm, 'gauge-inv', r.is_zero_matrix, [ (r[:,j]).is_zero_matrix for j in range(10)] if not r.is_zero_matrix else '')
    Jz = rotgen()
    for n,M in Ms.items():
        print(n, 'commutes Jz', (M*Jz - Jz*M).applyfunc(sp.expand).is_zero_matrix)
