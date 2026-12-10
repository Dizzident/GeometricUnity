import sympy as sp, numpy as np, itertools, random
from gu import *
Ms = load(); G = gauge_vectors(); Jz = rotgen()
E,H,ar,ab,ax,c1,c2,c3,c4,W = sp.symbols('E H a_r a_b a_x c1 c2 c3 c4 W')
SY = {'E':E,'H':H,'ar':ar,'ab':ab,'ax':ax,'c1':E*c1,'c2':E*c2,'c3':E*c3,'c4':E*c4}
def Mtot(**kw):
    """kw: values for E,H,ar,ab,ax,c1..c4 (default 0)."""
    M = sp.zeros(NF,NF)
    e = kw.get('E',0)
    for n in Ms:
        val = kw.get(n,0)
        if val == 0: continue
        if n in ('c1','c2','c3','c4'): val = val*e
        M += val*Ms[n]
    return M
# helicity bases
VS = {}
for m in range(-2,3):
    ns = (Jz - sp.I*m*sp.eye(NF)).nullspace()
    VS[m] = sp.Matrix.hstack(*ns)
assert sum(VS[m].shape[1] for m in VS) == NF
def block(M,m):
    V = VS[m]
    return (V.H*M*V).applyfunc(sp.expand)
def gauge_in_sector(m):
    """gauge vectors expressed in sector basis (columns)"""
    V = VS[m]
    # solve V x = g for those g combos lying in sector: project using V^H
    Gm = (V.H*V).inv()*V.H*G
    # combos of G of definite helicity: take column space rank
    return Gm
def numrank(M, subs):
    return sp.Matrix(M.subs(subs)).rank()
def pick_minor(B, subs, r):
    """find index set S of size r with nonsingular principal minor at numeric point"""
    Bn = np.array(B.subs(subs).evalf(30), dtype=complex)
    n = B.shape[0]; best=None;bv=0
    for S in itertools.combinations(range(n), r):
        d = abs(np.linalg.det(Bn[np.ix_(S,S)]))
        if d > bv: bv=d;best=S
    return list(best)
def ddet(B):
    dm = B.to_DM()
    try:
        return sp.factor(dm.det().as_expr())
    except Exception as ex:
        return sp.factor(B.det(method='berkowitz'))
def residue_inertia(M, subs, w0, tol=1e-7):
    """M symbolic in w (and others); numeric float inertia of w*N^dag dM/dw N on kernel at w=w0 (gauge dirs give zeros)."""
    dM = M.diff(w)
    f = sp.lambdify(w, M.subs(subs), 'numpy'); g = sp.lambdify(w, dM.subs(subs), 'numpy')
    A = np.array(f(w0), dtype=complex); D = np.array(g(w0), dtype=complex)
    u,s,vh = np.linalg.svd(A)
    N = vh.conj().T[:, s < tol*max(1,s.max())]
    R = (N.conj().T @ D @ N)*w0
    ev = np.linalg.eigvalsh((R+R.conj().T)/2)
    sc = max(1e-30, abs(ev).max())
    return N.shape[1], int((ev > 1e-6*sc).sum()), int((ev < -1e-6*sc).sum())
