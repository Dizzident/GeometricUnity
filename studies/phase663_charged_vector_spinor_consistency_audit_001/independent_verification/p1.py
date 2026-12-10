"""Independent check of phase662 claims (a)-(c). Own conventions.
metric (+,-,-,-); chiral basis; right-handed = gamma5 = +1 (lower two comps).
Field vector Psi = (xi_mu^alpha [8], phi_I^beta [2 each]); psi_mu = (0, xi_mu), phi = (phi, 0).
"""
import sympy as sp, itertools, random, sys
from sympy.combinatorics import Permutation
from sympy import Matrix, I, Rational as R, zeros, eye

s0 = eye(2); s1 = Matrix([[0,1],[1,0]]); s2 = Matrix([[0,-I],[I,0]]); s3 = Matrix([[1,0],[0,-1]])
def blk(a,b,c,d): return Matrix(sp.BlockMatrix([[a,b],[c,d]]))
Z2 = zeros(2)
g = [blk(Z2,s0,s0,Z2)] + [blk(Z2,s,-s,Z2) for s in (s1,s2,s3)]   # gamma^mu
eta = sp.diag(1,-1,-1,-1)
gl = [sum((eta[m,n]*g[n] for n in range(4)), zeros(4)) for m in range(4)]  # gamma_mu
g5 = I*g[0]*g[1]*g[2]*g[3]
assert g5 == sp.diag(-1,-1,1,1)

def setup(n):
    N = 8+2*n
    # linear maps C^N -> C^4
    psi = []
    for mu in range(4):
        M = zeros(4,N); M[2,2*mu] = 1; M[3,2*mu+1] = 1; psi.append(M)   # psi_mu lower index
    lam = sum((g[mu]*psi[mu] for mu in range(4)), zeros(4,N))            # gamma^mu psi_mu
    psih = [psi[mu] - gl[mu]*lam/4 for mu in range(4)]
    Phi = [lam]
    for i in range(n):
        M = zeros(4,N); M[0,8+2*i] = 1; M[1,8+2*i+1] = 1; Phi.append(M)
    return N, psi, lam, psih, Phi

def words(n, p):
    """p = contravariant p^mu list. returns T1, T2[I], T3[I][J] as NxN matrices (sesquilinear: row=conj)."""
    N, psi, lam, psih, Phi = setup(n)
    pl = [eta[m,m]*p[m] for m in range(4)]
    pslash = sum((g[m]*pl[m] for m in range(4)), zeros(4))
    T1 = sum((eta[m,m]*psih[m].H*g[0]*pslash*psih[m] for m in range(4)), zeros(N))
    pdot = sum((p[m]*psih[m] for m in range(4)), zeros(4,N))  # p^mu psihat_mu
    T2 = [Ph.H*g[0]*pdot for Ph in Phi]
    T3 = [[PI.H*g[0]*pslash*PJ for PJ in Phi] for PI in Phi]
    return T1, T2, T3

def Kmat(n, a, b, A, p):
    T1,T2,T3 = words(n,p)
    N = T1.shape[0]
    K = a*T1
    for i in range(n+1):
        K += b[i]*T2[i] + sp.conjugate(b[i])*T2[i].H
        for j in range(n+1):
            K += A[i,j]*T3[i][j]
    return K.applyfunc(sp.expand)

def helicity_basis(n):
    """columns: eigenvectors of J_z (rotation about 3-axis), with their helicity labels."""
    N = 8+2*n
    vecs = {'t':(1,0,0,0),'z':(0,0,0,1),'+':(0,1,I,0),'-':(0,1,-I,0)}
    mv = {'t':0,'z':0,'+':1,'-':-1}
    cols = []; hel = []
    for name,v in vecs.items():
        for al,ms in ((0,R(1,2)),(1,-R(1,2))):
            c = zeros(N,1)
            for mu in range(4): c[2*mu+al] = v[mu]
            cols.append(c); hel.append(mv[name]+ms)
    for i in range(n):
        for al,ms in ((0,R(1,2)),(1,-R(1,2))):
            c = zeros(N,1); c[8+2*i+al] = 1; cols.append(c); hel.append(ms)
    return cols, hel

Es = sp.symbols('E', real=True)

def blocks(n, a, b, A):
    K = Kmat(n,a,b,A,[Es,0,0,1])
    cols,hel = helicity_basis(n)
    U = Matrix.hstack(*cols)
    Kh = (U.H*K*U).applyfunc(sp.expand)
    out = {}
    for h in sorted(set(hel)):
        idx = [i for i,x in enumerate(hel) if x==h]
        # check block-diagonality
        for i in idx:
            for j in range(len(hel)):
                if hel[j]!=h: assert sp.simplify(Kh[i,j])==0, "not helicity-diagonal"
        out[h] = Kh.extract(idx,idx)
    return out

def inertia(H):
    """inertia (pos,neg,zero) of exact Hermitian matrix via characteristic polynomial sign counting."""
    H = Matrix(H)
    m = H.shape[0]
    if m==0: return (0,0,0)
    x = sp.symbols('x')
    cp = sp.Poly(H.charpoly(x).as_expr(), x)
    # count roots
    zero = 0
    c = cp.all_coeffs()
    while c and c[-1]==0: c.pop(); zero += 1
    q = sp.Poly(c, x) if c else sp.Poly(1,x)
    pos = sp.Poly(q, x).count_roots(0, None) if q.degree()>0 else 0
    pos = q.count_roots(inf=0, sup=None) if q.degree()>0 else 0
    neg = q.degree()-pos
    return (pos,neg,zero)

def analyse_block(Kb):
    """Kb: Hermitian pencil in E (k=1). Returns dict with structure + health."""
    m = Kb.shape[0]
    T = Kb.diff(Es)
    res = {'size':m}
    # remove common kernel of T and S (absent combinations)
    S = (Kb.subs(Es,0))
    ck = Matrix.vstack(T,S).nullspace()
    res['absent'] = len(ck)
    if ck:
        # restrict to a complement
        comp = Matrix.hstack(*ck).H.nullspace()
        if not comp:
            res.update(healthy=True, roots={}, gauge=0, regular=True); return res
        C = Matrix.hstack(*comp)
        Kb = (C.H*Kb*C).applyfunc(sp.expand); T = Kb.diff(Es); m = Kb.shape[0]
    d = sp.factor(Kb.det())
    res['det'] = d
    rk = Kb.rank()   # over Q(E)
    ngauge = m-rk
    res['gauge'] = ngauge
    # product of finite elementary divisors: gcd of rk x rk minors
    if ngauge==0:
        gp = sp.Poly(sp.expand(Kb.det()), Es)
    else:
        gp = None
        for rows in itertools.combinations(range(m), rk):
            for cs in itertools.combinations(range(m), rk):
                mn = sp.expand(Kb.extract(list(rows),list(cs)).det())
                if mn!=0:
                    pm = sp.Poly(mn, Es)
                    gp = pm if gp is None else sp.gcd(gp, pm)
    res['divisor'] = sp.factor(gp.as_expr())
    roots = sp.roots(gp, Es)
    res['roots'] = dict(roots)
    healthy = True; why = []
    if sum(roots.values()) != gp.degree(): healthy=False; why.append('non-rational/complex roots')
    # polynomial gauge vectors
    gv = []
    if ngauge:
        for v in Kb.nullspace():
            den = sp.lcm([sp.fraction(sp.together(x))[1] for x in v])
            v = (v*den).applyfunc(sp.cancel)
            import functools; gc = functools.reduce(sp.gcd,[sp.Poly(x,Es) for x in v if x!=0])
            v = (v/gc.as_expr()).applyfunc(sp.cancel)
            gv.append(v)
        res['gauge_vecs'] = gv
        res['gauge_deg'] = [max(sp.Poly(x,Es).degree() for x in v if x!=0) for v in gv]
    phys = {}
    for r,mult in roots.items():
        if r not in (1,-1): healthy=False; why.append('root off cone %s'%r)
        Nn = Kb.subs(Es,r).nullspace()
        Nm = Matrix.hstack(*Nn)
        G = (Nm.H*T*Nm).applyfunc(sp.simplify)
        ine = inertia(G)
        geo = len(Nn)-ngauge
        phys[r] = dict(alg=mult, geo=geo, Tinertia=ine)
        if geo!=mult: healthy=False; why.append('non-semisimple at %s (alg %d geo %d)'%(r,mult,geo))
        if ine[1]>0: healthy=False; why.append('wrong-sign at %s'%r)
        if ine[0]!=geo: healthy=False; why.append('null-norm physical at %s'%r) if 'non-semi' not in ''.join(why) else None
    res['phys']=phys; res['healthy']=healthy; res['why']=why
    res['Tinertia_full'] = inertia(T)
    return res

def analyse(n,a,b,A, verbose=False):
    bl = blocks(n,a,b,A)
    out = {}
    healthy = True
    for h,Kb in bl.items():
        r = analyse_block(Kb); out[h]=r
        healthy &= r['healthy']
        if verbose: print(' h=%s size %d gauge %d divisor %s phys %s Tfull %s %s'%(h,r['size'],r['gauge'],r.get('divisor'),r.get('phys'),r.get('Tinertia_full'),r.get('why')))
    N32 = sum(v['geo'] for r_,v in out[R(3,2)].get('phys',{}).items())
    N12 = sum(v['geo'] for r_,v in out[R(1,2)].get('phys',{}).items())
    return healthy, N32, N12, out

if __name__=="__main__":
    # ---- (a) count invariants: independence of the 4 words + dimension of invariant space
    p = sp.symbols('p0:4', real=True)
    T1,T2,T3 = words(0,list(p))
    ws = [T1, T2[0]+T2[0].H, I*(T2[0]-T2[0].H), T3[0][0]]
    vecs = []
    for W in ws:
        row=[]
        for m in range(4):
            Wm = W.diff(p[m]); row += list(Wm)
        vecs.append(row)
    # real-linear independence: stack real & imag parts
    M = Matrix([[sp.re(x) for x in v]+[sp.im(x) for x in v] for v in vecs])
    print("(a) real rank of the 4 Hermitian words:", M.rank())
    # dimension of the full invariant space: K^mu (4 x 8x8 complex), invariance under so(1,3)
    import numpy as np
    gn = [np.array(x.tolist(),dtype=complex) for x in g]
    etan = np.diag([1.,-1,-1,-1])
    def vecgen(a_,b_):  # (J_ab)^mu_nu acting on contravariant vectors
        J = np.zeros((4,4));
        # (J^{ab})^mu_nu = eta^{a mu} delta^b_nu - eta^{b mu} delta^a_nu
        J[a_,b_] += etan[a_,a_]; J[b_,a_] -= etan[b_,b_]; return J
    gens = []
    for a_,b_ in itertools.combinations(range(4),2):
        Sab = 0.25*(gn[a_]@gn[b_]-gn[b_]@gn[a_])   # spinor generator (acts on 4-comp)
        SR = Sab[2:,2:]                            # on right-handed comps
        J = vecgen(a_,b_)
        # acting on xi_mu (covariant index): delta xi_mu = -(J^T) ... use covariant rep: J_cov = -J^T
        Jc = -J.T
        G = np.kron(Jc, np.eye(2)) + np.kron(np.eye(4), SR)   # on xi_{mu alpha}
        gens.append((J,G))
    # unknown K^mu: condition  K(p) invariant: for p -> p + eps J p, Psi -> Psi + eps G Psi :
    #   sum_nu J^mu_nu ... : K^mu p_mu-form: L = Psi^dag K^mu Psi p_mu (p covariant) ; use p covariant with Jc.
    # invariance: G^dag K^mu + K^mu G + sum_nu K^nu (Jc)_{nu mu} = 0
    rows=[]
    nvar = 4*64
    def idx(mu,i,j): return mu*64+i*8+j
    for (J,G) in gens:
        Jc = -J.T
        for mu in range(4):
            for i in range(8):
                for j in range(8):
                    row = np.zeros(nvar,dtype=complex)
                    for k_ in range(8):
                        row[idx(mu,k_,j)] += np.conj(G[k_,i])
                        row[idx(mu,i,k_)] += G[k_,j]
                    for nu in range(4):
                        row[idx(nu,i,j)] += Jc[nu,mu]
                    rows.append(row)
    Mx = np.array(rows)
    sv = np.linalg.svd(Mx, compute_uv=False)
    print("(a) complex dim of Lorentz-invariant first-order sesquilinear symbols on a RH Weyl vector-spinor:", int(np.sum(sv<1e-9)), "(=> same number of real Hermitian invariants)")
    # check my 4 words lie in it
    for W in ws:
        v = np.array([complex(W.diff(p[m]).subs({q:0 for q in p})[i,j])*etan[m,m] for m in range(4) for i in range(8) for j in range(8)])
        print("    word invariant residual:", np.abs(Mx@v).max())

    # ---- n=0 sanity: standard RS word  psibar_mu gamma^{mu nu rho} p_nu psi_rho
    N,psi,lam,psih,Phi = setup(0)
    pl = [eta[m,m]*p[m] for m in range(4)]
    def g3(m,n_,r):
        tot = zeros(4)
        for perm in itertools.permutations([(m),(n_),(r)]):
            sgn = Permutation([[m,n_,r].index(x) for x in perm]).signature() if len({m,n_,r})==3 else 0
            tot += sgn*g[perm[0]]*g[perm[1]]*g[perm[2]]
        return tot/6
    KRS = zeros(8)
    for m in range(4):
        for n_ in range(4):
            for r in range(4):
                if len({m,n_,r})<3: continue
                KRS += psi[m].H*g[0]*g3(m,n_,r)*pl[n_]*psi[r]
    KRS = KRS.applyfunc(sp.expand)
    a_,br,bi,al = sp.symbols('a br bi al', real=True)
    eqs = (a_*ws[0]+br*ws[1]+bi*ws[2]+al*ws[3]-KRS).applyfunc(sp.expand)
    conds=[]
    for x in eqs:
        conds += [c for c in sp.Poly(x,*p).coeffs()]
    sol = sp.solve(conds,[a_,br,bi,al],dict=True)
    print("RS word psibar gamma^{mu nu rho} p_nu psi in (a, Re b, Im b, alpha):", sol)
    s=sol[0]; bb = s[br]-I*s[bi]   # coefficient b multiplies T2 ; ws[1]=T2+T2^dag, ws[2]=i(T2-T2^dag) => b = br + i*bi
    bb = s[br]+I*s[bi]
    print("   2 a alpha - 3|b|^2 =", sp.simplify(2*s[a_]*s[al]-3*abs(bb)**2))
