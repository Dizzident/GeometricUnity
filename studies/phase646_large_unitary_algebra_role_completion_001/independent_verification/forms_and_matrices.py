#!/usr/bin/env python3
"""Claim 2 (invariant forms, exact signed union-find) + matrix cross-checks (integer numpy) + brute-force small control."""
import itertools, random, sys
import numpy as np
from collections import Counter, defaultdict
sys.path.insert(0, "/tmp/claude-1000/s/072839315055/scratchpad/chk/646")
pc = lambda x: bin(x).count("1")

def mk_mul(G):
    def mul(a, b):
        s = 0; t = a >> 1
        while t:
            s += pc(t & b); t >>= 1
        sg = -1 if s & 1 else 1
        c = a & b; i = 0
        while c:
            if c & 1 and G[i] < 0: sg = -sg
            c >>= 1; i += 1
        return sg, a ^ b
    return mul

# ======================= CLAIM 2: exact invariant bilinear forms =======================
def invariant_forms(G, tan, space):
    """All bilinear forms B on span(space) (blades) with B([L,x],y)+B(x,[L,y])=0 for L in tangent bivectors.
    ad_L maps a blade to 0 or +-2*blade, so every constraint has <=2 terms: signed union-find with zero marking.
    Returns list of components: each a dict {(x,y): sign} (free parameter), exact."""
    mul = mk_mul(G)
    idx = {b: i for i, b in enumerate(space)}
    n = len(space)
    par = list(range(n * n)); sgn = [1] * (n * n); zero = [False] * (n * n)
    def find(u):
        s = 1; r = u
        while par[r] != r:
            s *= sgn[r]; r = par[r]
        # path compress
        cur = u; cs = s
        while par[cur] != cur:
            nxt = par[cur]; ns = cs * sgn[cur]
            par[cur] = r; sgn[cur] = cs
            cur = nxt; cs = ns
        return r, s
    def ad(L, x):
        s1, m = mul(L, x); s2, _ = mul(x, L)
        return (s1 - s2), m        # coefficient in {0,+-2}
    lor = [(1 << a) | (1 << b) for a, b in itertools.combinations(tan, 2)]
    for L in lor:
        for x in space:
            cx, xm = ad(L, x)
            for y in space:
                cy, ym = ad(L, y)
                # cx*B(xm,y) + cy*B(x,ym) = 0
                terms = []
                if cx != 0:
                    assert xm in idx
                    terms.append((cx, idx[xm] * n + idx[y]))
                if cy != 0:
                    assert ym in idx
                    terms.append((cy, idx[x] * n + idx[ym]))
                if len(terms) == 1:
                    r, s = find(terms[0][1]); zero[r] = True
                elif len(terms) == 2:
                    (c1, u1), (c2, u2) = terms
                    r1, s1 = find(u1); r2, s2 = find(u2)
                    # c1*s1*R1 + c2*s2*R2 = 0  -> R1 = -(c2 s2)/(c1 s1) R2 ; |c|=2 both
                    rel = -(c2 * s2) // (c1 * s1) if (c2 * s2) % (c1 * s1) == 0 else None
                    assert rel in (1, -1)
                    if r1 == r2:
                        if rel != 1: zero[r1] = True
                    else:
                        par[r1] = r2; sgn[r1] = rel
                        zero[r2] = zero[r2] or zero[r1]
    comps = defaultdict(dict)
    for u in range(n * n):
        r, s = find(u)
        if not zero[r]:
            comps[r][(space[u // n], space[u % n])] = s
    return list(comps.values())

def analyse(G, tan, label):
    mul = mk_mul(G)
    nax = len(G)
    TM = sum(1 << a for a in tan)
    p_of = lambda J: pc(J & TM)
    for name, ps in [("p=1", (1,)), ("p=3", (3,)), ("p=2", (2,)), ("p=1,3", (1, 3)), ("p=1,2,3", (1, 2, 3)), ("all p", (0, 1, 2, 3, 4))]:
        space = [J for J in range(1 << nax) if p_of(J) in ps]
        comps = invariant_forms(G, tan, space)
        # each component is supported on pairs; symmetric forms: components closed under transpose with sign +;
        # antisymmetric: closed with sign -; otherwise pairs of components (c, c^T) give one sym + one antisym.
        compkey = {}
        for ci, c in enumerate(comps):
            for k in c: compkey[k] = ci
        nsym = nanti = 0; seen = set()
        for ci, c in enumerate(comps):
            if ci in seen: continue
            (x, y), s = next(iter(c.items()))
            cj = compkey.get((y, x))
            assert cj is not None
            if cj == ci:
                if comps[ci][(y, x)] == s: nsym += 1
                else: nanti += 1
            else:
                nsym += 1; nanti += 1; seen.add(cj)
            seen.add(ci)
        m = len(space)
        print(f"  [{label}] {name:8s} dim {m:4d}: invariant bilinear forms {len(comps):4d} = {nsym} sym + {nanti} antisym")
        if ps in ((1,), (3,), (2,), (1, 3), (1, 2, 3)):
            # no-PSD certificate. For every invariant symmetric form B (any combination), exhibit, for each blade x,
            # a vector x' with B(x',x') = -B(x,x):  p odd: x' = another tangent axis choice related by a sign flip of eta;
            # check on the basis of ALL invariant forms that diagonal entries satisfy B(x,x) = -B(x',x') for the
            # explicit partner map, and (for PSD => radical) that this covers every blade.
            # partner map: x -> J(x) where for p=2: left mult by tangent volume; for p=1,3: swap the time axis e_t
            # for a space axis (or vice versa) inside the tangent part.
            t0 = tan[0]; t1 = tan[1]
            def partner(x):
                if p_of(x) == 2:
                    return mul(TM, x)[1]
                has0 = (x >> t0) & 1
                # find a spatial axis with opposite occupancy to swap with time axis
                for a in tan[1:]:
                    if ((x >> a) & 1) != has0:
                        return x ^ (1 << t0) ^ (1 << a)
                raise RuntimeError
            ok = True
            for c in comps:
                for (x, y), s in c.items():
                    if x == y:
                        xp = partner(x)
                        if c.get((xp, xp)) != -s: ok = False
            # also need: components that have no diagonal entry contribute nothing to B(x,x) -- automatically fine.
            # and every blade has a partner:
            print(f"        diagonal sign-flip certificate B(x',x') = -B(x,x) for all invariant forms, all blades x: {ok}")

print("CLAIM2: exact invariant forms under ad spin(1,3)")
analyse([1, -1, -1, -1], [0, 1, 2, 3], "Cl(1,3) alone")
analyse([1, -1, -1, -1, 1, 1], [0, 1, 2, 3], "Cl(1,3)xCl(2,0), W dim 4")
analyse([1, -1, -1, -1, 1, 1, 1, -1], [0, 1, 2, 3], "Cl(1,3)xCl(3,1), W dim 16")

# random PSD search control on the reduced case (float, not a proof): random combos of sym forms on p=2 (x) W
G = [1, -1, -1, -1, 1, 1]; tan = [0, 1, 2, 3]
for ps in [(1, 3), (2,), (1, 2, 3)]:
    space = [J for J in range(64) if pc(J & 15) in ps]
    comps = invariant_forms(G, tan, space)
    idx = {b: i for i, b in enumerate(space)}
    mats = []
    for c in comps:
        M = np.zeros((len(space),) * 2)
        for (x, y), s in c.items(): M[idx[x], idx[y]] = s
        mats.append(M)
    rng = np.random.default_rng(1)
    worst = -1e9
    for _ in range(3000):
        co = rng.normal(size=len(mats))
        B = sum(c * M for c, M in zip(co, mats)); B = B + B.T
        ev = np.linalg.eigvalsh(B)
        nz = ev[np.abs(ev) > 1e-9]
        if len(nz) == 0: continue
        worst = max(worst, nz.min() * 1.0 if nz.min() > 0 else -1, )
        assert nz.min() < 0 < nz.max()
        assert abs(sum(ev > 1e-9) - sum(ev < -1e-9)) <= len(space) // 2  # (1,3)-type inertia allowed for odd p
    print(f"  random control p={ps}: 3000 random invariant symmetric forms all indefinite; trace(B)=0 not assumed")

# ======================= matrix rep of Cl(7,7) and cross-checks =======================
X = np.array([[0, 1], [1, 0]], dtype=np.int64); Yr = np.array([[0, 1], [-1, 0]], dtype=np.int64)
Z = np.array([[1, 0], [0, -1]], dtype=np.int64); I2 = np.eye(2, dtype=np.int64)
def jw(nq):
    pos, neg = [], []
    for k in range(nq):
        for T, lst in ((X, pos), (Yr, neg)):
            M = np.array([[1]], dtype=np.int64)
            for j in range(nq):
                M = np.kron(M, Z if j < k else (T if j == k else I2))
            lst.append(M)
    return pos, neg
pos, neg = jw(7)
gam = pos + neg          # axes 0..6 positive, 7..13 negative  (same axis labelling as blades.py)
G14 = [1] * 7 + [-1] * 7
mul = mk_mul(G14)
for a in range(14):
    assert (gam[a] @ gam[a] == G14[a] * np.eye(128, dtype=np.int64)).all()
    for b in range(a):
        assert (gam[a] @ gam[b] + gam[b] @ gam[a] == 0).all()
def bmat(J):
    M = np.eye(128, dtype=np.int64)
    for a in range(14):
        if (J >> a) & 1: M = M @ gam[a]
    return M
random.seed(7)
ok = True
for _ in range(300):
    a = random.randrange(1 << 14); b = random.randrange(1 << 14)
    s, m = mul(a, b)
    ok &= bool((bmat(a) @ bmat(b) == s * bmat(m)).all())
print("\nMATRIX: blade sign rule agrees with 128x128 matrices on 300 random products:", ok)
H = bmat(sum(1 << a for a in range(7, 14)))
print("  H symmetric:", bool((H == H.T).all()), " H^2 = 1:", bool((H @ H == np.eye(128, dtype=np.int64)).all()), " trace H:", int(np.trace(H)))
ph_is_i = lambda J: pc(J) % 4 in (0, 3)
okU = True; ncheck = 0
for J in random.sample(range(1 << 14), 1500) + [0, (1 << 14) - 1]:
    E = bmat(J)
    if ph_is_i(J):   # (iE)^dag H + H (iE) = i(-E^T H + H E)
        okU &= bool((-E.T @ H + H @ E == 0).all()) and not bool((E.T @ H + H @ E == 0).all())
    else:
        okU &= bool((E.T @ H + H @ E == 0).all())
    ncheck += 1
print(f"  f_J in u(H) by matrices on {ncheck} sampled blades (and wrong phase excluded):", okU)

# family projector and cubic invariant by matrices
TAN = [0, 7, 8, 9]; INT = [1, 2, 3, 4, 5, 6, 10, 11, 12, 13]
TM = sum(1 << a for a in TAN); IM = sum(1 << a for a in INT)
w4 = bmat(TM).astype(np.complex128); w10 = bmat(IM).astype(np.complex128)
Id = np.eye(128)
P = (Id - 1j * w4) @ (Id - 1j * w10) / 4      # w4 = +i, w10 = +i
print("  family projector: P^2=P:", np.allclose(P @ P, P), " rank:", round(np.trace(P).real))
p_of = lambda J: pc(J & TM); q_of = lambda J: pc(J & IM)
def fm(J): return (1j if ph_is_i(J) else 1) * bmat(J).astype(np.complex128)
def Dm(Xm, Ym, Zm): return np.trace(P @ Xm @ (Ym @ Zm + Zm @ Ym))
B02 = [J for J in range(1 << 14) if (p_of(J), q_of(J)) == (0, 2)]
B42 = [J for J in range(1 << 14) if (p_of(J), q_of(J)) == (4, 2)]
B04 = [J for J in range(1 << 14) if (p_of(J), q_of(J)) == (0, 4)]
mx = 0
rng = np.random.default_rng(3)
F90 = [fm(J) for J in B02 + B42]
for _ in range(40):
    c = rng.integers(-3, 4, size=(3, 90))
    Xs = [sum(int(ci) * F for ci, F in zip(row, F90) if ci) for row in c]
    mx = max(mx, abs(Dm(*Xs)), abs(np.trace(P @ Xs[0])))
print("  max |D|, |tr| on 40 random integer triples from the 90-dim (0,2)+(4,2) [dense matrices]:", mx)
# non-zero examples
a = fm(sum(1 << x for x in (1, 2))); b = fm(sum(1 << x for x in (3, 4, 5, 6))); c = fm(sum(1 << x for x in (10, 11, 12, 13)))
print("  D(e12, e3456, e_10..13) =", Dm(a, b, c), " ; D(i,i,i) =", Dm(1j * Id, 1j * Id, 1j * Id), "; tr(i) =", np.trace(P * 1j))
A4 = fm(sum(1 << x for x in (1, 2, 3, 4))); B4 = fm(sum(1 << x for x in (3, 4, 5, 6))); C4 = fm(sum(1 << x for x in (1, 2, 5, 6)))
print("  D(f1234, f3456, f1256) =", Dm(A4, B4, C4))
# real trace vs complex trace remark: compact u(1) generator i
print("  NOTE Re-part of D(i,i,i):", Dm(1j * Id, 1j * Id, 1j * Id).real, "(a real-trace criterion would miss the u(1) anomaly)")
# H pairs which sectors?  P_(a,b) = (1 - a i w4)(1 - b i w10)/4
def Pab(a, b): return (Id - a * 1j * w4) @ (Id - b * 1j * w10) / 4
Hc = H.astype(np.complex128)
for (a, b) in [(1, 1)]:
    for (a2, b2) in [(1, 1), (1, -1), (-1, 1), (-1, -1)]:
        v = np.abs(Pab(a2, b2).conj().T @ Hc @ Pab(a, b)).max()
        print(f"  H pairing between sector (w4=+i,w10=+i) and (w4={a2:+d}i,w10={b2:+d}i): {'non-zero' if v > 1e-9 else 'zero'}")

# ======================= brute-force small control: Cl(1,3) x Cl(3,1) = R(16) =======================
pos4, neg4 = jw(4)
g8 = pos4 + neg4  # 0..3 positive, 4..7 negative ; tangent: axis 0 (+), 4,5,6 (-) ; internal: 1,2,3 (+), 7 (-)
tan8 = [0, 4, 5, 6]
H8 = np.eye(16, dtype=np.int64)
for a in range(4, 8): H8 = H8 @ g8[a]
print("\nSMALL CONTROL Cl(1,3)xCl(3,1): H8 symmetric:", bool((H8 == H8.T).all()), "antisym:", bool((H8 == -H8.T).all()))
# if H8 is antisymmetric, the Hermitian form is i*H8
Hh = H8.astype(np.complex128) if (H8 == H8.T).all() else 1j * H8.astype(np.complex128)
print("  Hermitian form inertia:", Counter(np.sign(np.round(np.linalg.eigvalsh(Hh), 9)).astype(int).tolist()))
L8 = [g8[a] @ g8[b] for a, b in itertools.combinations(tan8, 2)]
# real-linear unknown X in M_16(C): X = A + iB (512 real unknowns); constraints X^dag Hh + Hh X = 0, [L,X]=0
def realify(rows):
    return np.concatenate([rows.real, rows.imag], axis=0)
n = 16
basis = []
for r in range(n):
    for c in range(n):
        for ph in (1, 1j):
            E = np.zeros((n, n), dtype=np.complex128); E[r, c] = ph; basis.append(E)
cols = []
for E in basis:
    v = [(E.conj().T @ Hh + Hh @ E).ravel()] + [(L @ E - E @ L).ravel() for L in L8]
    v = np.concatenate(v)
    cols.append(np.concatenate([v.real, v.imag]))
A = np.array(cols).T
u, s, vt = np.linalg.svd(A)
rank = int((s > 1e-9).sum())
null = vt[rank:]
print("  centraliser of spin(1,3) in u(H): real dim", null.shape[0], " (gap:", s[rank - 1] if rank else None, ")")
gb = [sum(co * E for co, E in zip(row, basis)) for row in null]
Gm = np.array([np.concatenate([g.real.ravel(), g.imag.ravel()]) for g in gb]).T
def coords(M):
    v = np.concatenate([M.real.ravel(), M.imag.ravel()])
    x, res, *_ = np.linalg.lstsq(Gm, v, rcond=None)
    assert np.allclose(Gm @ x, v, atol=1e-8)
    return x
ads = [np.array([coords(g @ h - h @ g) for h in gb]).T for g in gb]
K = np.array([[np.trace(a @ b) for b in ads] for a in ads])
ev = np.linalg.eigvalsh((K + K.T) / 2)
print("  Killing inertia (+,-,0):", int((ev > 1e-7).sum()), int((ev < -1e-7).sum()), int((np.abs(ev) <= 1e-7).sum()),
      "  [gl(4,C): 15,15,2 ; u(2,2)+u(2,2): 16,14,2 ; gl(4,R)^2: 18,12,2]")
# maximal compact dimension via Cartan involution X -> -X^dag (valid if stable)
stable = all(np.allclose(Gm @ coords(-g.conj().T), np.concatenate([(-g.conj().T).real.ravel(), (-g.conj().T).imag.ravel()]), atol=1e-8) for g in gb)
Th = np.array([coords(-g.conj().T) for g in gb]).T
evt = np.linalg.eigvals(Th).real
print("  theta-stable:", stable, " compact dim:", int((evt > 0.5).sum()), " noncompact:", int((evt < -0.5).sum()))
# centre
cen_rows = np.concatenate([a for a in ads], axis=0)
sc = np.linalg.svd(cen_rows, compute_uv=False)
print("  centre dim:", int((sc < 1e-8).sum()))
# commutant in full M_16(C)
colsC = []
for r in range(n):
    for c in range(n):
        E = np.zeros((n, n), dtype=np.complex128); E[r, c] = 1
        colsC.append(np.concatenate([(L @ E - E @ L).ravel() for L in L8]))
sC = np.linalg.svd(np.array(colsC).T, compute_uv=False)
print("  commutant of spin(1,3) in M_16(C): complex dim", 256 - int((sC > 1e-9).sum()), "(Schur: 2*4^2 = 32)")
