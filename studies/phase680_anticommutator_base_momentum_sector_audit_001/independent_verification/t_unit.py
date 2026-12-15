import numpy as np, time, sys
from fractions import Fraction as Fr
import hess, geo, mrep
side = sys.argv[1]
t0=time.time(); cx = hess.Ctx(side); R = cx.R; g = cx.g; print('ctx %.1fs'%(time.time()-t0), 'U rows', len(cx.urows))
rng = np.random.default_rng(5)
# 1. fast O_of_W vs einsum reference
Wm = rng.standard_normal((14,14,128,128))
a0,a1 = R.O_of_W(Wm.copy()); t1=time.time(); b0,b1 = cx.O_of_W(Wm.copy()); print('fast O_of_W %.3fs'%(time.time()-t1), 'max diff', np.abs(a0-b0).max(), np.abs(a1-b1).max(), 'scale', np.abs(a0).max())
# brute-force definition check of O_of_W for one j on small random W (direct triple loop)
j=5; acc0=np.zeros((128,128)); accO=np.zeros((128,128))
for a in range(14):
    for b in range(14):
        if len({a,b,j})<3: continue
        Gam = R.G[j]@R.G[a]@R.G[b]/(g[a]*g[b])
        acc0 -= Gam@Wm[a,b] + Wm[a,b]@Gam
        GO = R.Omh@Gam
        accO -= GO@Wm[a,b] + Wm[a,b]@GO
print('brute force j=5: ', np.abs(acc0-b0[j]).max(), np.abs(accO-b1[j]).max())
# 2. random fields from basis combos (integers)
def rnd(k=6):
    co = np.zeros(cx.n); idx = rng.choice(cx.n, k, replace=False); co[idx] = rng.integers(-3,4,k); return cx.combo_dense(co)
T = rng.standard_normal((14,128,128))/10; s = rng.standard_normal((14,128,128))/10; t = rng.standard_normal((14,128,128))/10
for rT in (0.0, 0.7):
    c3 = lambda X: R.c3(X, rT)
    # exact second difference of a cubic: D2c3(T)[s,t] = [c3(T+s+t) - c3(T+s-t) - c3(T-s+t) + c3(T-s-t)]/4
    fd = (c3(T+s+t) - c3(T+s-t) - c3(T-s+t) + c3(T-s-t))/4
    pT = cx.prep_T(T)
    def At(x, y, z):
        X0, XO = cx.O_of_W(R.wedge_sym(y, z)); return R.pair(x, X0 + rT*XO)
    three = At(s,T,t) + At(t,T,s) + At(T,s,t)
    P0,PO = pT['P']; Y = R.Y_of(P0,t) + rT*R.Y_of(PO,t)
    print('rT',rT,' D2c3 finite-diff', fd, ' three placements', three, ' At(T;s,t)', At(T,s,t), ' via Y', R.pair(s, Y))
    # study's formula: c3(T) = 2 sum_{j,a,b distinct} g^j g^a g^b scal(Gam_jab T_j T_a T_b)
    acc=0.0
    for j in range(14):
        for a in range(14):
            for b in range(14):
                if len({a,b,j})<3: continue
                Gam = (np.eye(128)+rT*R.Omh)@R.G[j]@R.G[a]@R.G[b]/(g[a]*g[b]*g[j])
                acc += np.trace(Gam@T[j]@T[a]@T[b])/128
    print('     c3(T)', c3(T), ' study formula 2*sum', 2*acc)
    # study's six-term dN formula: (dN(T)t)_j = -2 sum g^a g^b (Gam T_a t_b - Gam t_b T_a + T_a t_b Gam - t_b T_a Gam + T_a Gam t_b - t_b Gam T_a)
    dN = np.zeros((14,128,128))
    for j in range(14):
        for a in range(14):
            for b in range(14):
                if len({a,b,j})<3: continue
                Gam = (np.eye(128)+rT*R.Omh)@R.G[j]@R.G[a]@R.G[b]/(g[a]*g[b])
                Ta=T[a]; tb=t[b]
                dN[j] -= 2*(Gam@Ta@tb - Gam@tb@Ta + Ta@tb@Gam - tb@Ta@Gam + Ta@Gam@tb - tb@Gam@Ta)
    print('     <s, dN(T) t> six-term formula of the study:', R.pair(s, dN), ' (mine:', three, ')')
# 3. pair_all vs pair
X = rnd(3000); v = cx.pair_all(X)
i = int(rng.integers(cx.n)); print('pair_all vs pair:', v[i], R.pair(cx.basis_dense(i), X))
# timing of one column
pT = cx.prep_T(T); t1=time.time(); cx.col(pT, t); print('one column %.3fs'%(time.time()-t1))
