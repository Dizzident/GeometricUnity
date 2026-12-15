"""x683 float library. INHERITED: lib682.Fam (x682), lib681 (verifier), their tables. OWN: r-continuous block data (affine in r), torch losses
with r as an unknown (index = inertia of Y^t K^-1 Y, Y = orthonormal basis of range(PA_b(r)) by QR of fixed pivot columns), on-shell system in (T,kappa,r).
BLOCK NUMBERS here are lib682's: 0 (p,P+), 1 (p,P-), 2 (k,P+), 3 (k,P-). Always print names."""
import sys, os, numpy as np, torch, scipy.linalg
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/x682'); sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/chk/681')
import lib682, lib681
torch.set_default_dtype(torch.float64)
NM = {0: '(p,P+)', 1: '(p,P-)', 2: '(k,P+)', 3: '(k,P-)'}
HERE = '/tmp/claude-1000/s/072839315055/scratchpad/x683/'
class FamR:
    def __init__(self):
        F0 = self.F0 = lib682.Fam(0.0); F2 = lib682.Fam(2.0); self.m = 59; self.piv = F0.piv
        self.blk = []
        for b in range(4):
            B0, B2 = F0.B[b], F2.B[b]; assert np.abs(B0['sc'] - B2['sc']).max() == 0
            d = dict(n=B0['n'], N=B0['rk'], ix=B0['ix'], sc=B0['sc'], P=B0['P'], R0=B0['R'], dR=(B2['R'] - B0['R']) / 2, Th0=B0['Th'], dTh=(B2['Th'] - B0['Th']) / 2, A0=B0['A'], dA=(B2['A'] - B0['A']) / 2)
            # fixed pivot columns of A(r) (chosen at r = 0.3 by pivoted QR)
            _, _, pv = scipy.linalg.qr(d['A0'] + 0.3 * d['dA'], pivoting=True); d['J'] = np.sort(pv[:d['N']])
            d['t'] = {k: torch.tensor(d[k]) for k in ('P', 'R0', 'dR', 'Th0', 'dTh', 'A0', 'dA')}
            self.blk.append(d)
        self.sc = F0.B[2]['sc']; assert np.array_equal(F0.piv, F0.ix[2]), 'stable subspace is not block 2 index set'
        sc = self.sc
        def eq(F): return F.cW / sc, F.DW * sc[None, :] / sc[:, None], np.einsum('kij,i,j->kij', F.QW, sc, sc) / sc[:, None, None]
        c0, D0, Q0 = eq(F0); c2, D2, Q2 = eq(F2)
        self.c0, self.dc, self.D0, self.dD, self.Q0, self.dQ = c0, (c2 - c0) / 2, D0, (D2 - D0) / 2, Q0, (Q2 - Q0) / 2
    # ---- numpy index (route 1) at any r ; T in ORIGINAL coordinates
    def K(self, b, T, kap, r):
        d = self.blk[b]; return d['R0'] + r * d['dR'] + kap * d['P'] + np.tensordot(T, d['Th0'] + r * d['dTh'], 1)
    def Z(self, b, r):
        d = self.blk[b]; u, s, vt = np.linalg.svd(d['A0'] + r * d['dA']); return vt[d['N']:].T, s[d['N'] - 1] / s[0]
    def index(self, b, T, kap, r):
        K = self.K(b, T, kap, r); Z, gap = self.Z(b, r); e = np.linalg.eigvalsh(K); ez = np.linalg.eigvalsh(Z.T @ K @ Z)
        return (int((e > 0).sum() - (ez > 0).sum()), int((e < 0).sum() - (ez < 0).sum())), float(np.abs(e).min()), float(np.abs(ez).min())
    def indices(self, T, kap, r): return [self.index(b, T, kap, r) for b in range(4)]
    # ---- on-shell system in equilibrated coordinates y = (x, kappa, r), T = sc * x
    def G(self, y):
        x = y[:59]; k, r = y[59], y[60]
        return self.c0 + r * self.dc + (self.D0 + r * self.dD) @ x + ((self.Q0 + r * self.dQ) @ x) @ x + k * x
    def Jy(self, y):
        x = y[:59]; k, r = y[59], y[60]; J = np.empty((59, 61))
        J[:, :59] = self.D0 + r * self.dD + 2 * ((self.Q0 + r * self.dQ) @ x) + k * np.eye(59); J[:, 59] = x; J[:, 60] = self.dc + self.dD @ x + (self.dQ @ x) @ x
        return J
    # ---- torch: eigenvalues of Y^t K^-1 Y for batch (T original coords [B,59], kap [B], r [B]) ; signs = index
    def lam(self, b, T, kap, r):
        d = self.blk[b]; t = d['t']; rr = r[:, None, None]
        K = t['R0'][None] + rr * t['dR'][None] + kap[:, None, None] * t['P'][None] + torch.einsum('bm,mij->bij', T, t['Th0']) + rr * torch.einsum('bm,mij->bij', T, t['dTh'])
        A = (t['A0'][None] + rr * t['dA'][None])[:, :, d['J']]
        Y, _ = torch.linalg.qr(A)
        S = Y.transpose(1, 2) @ torch.linalg.solve(K, Y); S = (S + S.transpose(1, 2)) / 2
        return torch.linalg.eigvalsh(S)
def block_loss(lam, sg, delta, temp):
    """sg = +1 pushes eigenvalues NEGATIVE (target index (0,N)); sg = -1 pushes positive (target (N,0)). a1_search's convention."""
    s = lam.detach().abs().median(1, keepdim=True).values + 1e-30; x = lam / s; v = sg * 2 * x / (1 + x * x)
    return (torch.nn.functional.softplus((v + delta) / temp) * temp).sum(1)
