#!/usr/bin/env python3
"""VERIFIER 681 route A: is the tables' A_I the symbol of O d_B in the direction theta^I (axis 13)?  (d(f t))_ab contains f' (th_a t_b - th_b t_a);
W_ab = delta_a13 t_b - delta_b13 t_a ; A_test t = (1/2) O_of_W(W) (same normalisation as c = O(F) with F_ab antisymmetric). Compare P A_test with P A_I."""
import sys, pickle
sys.dont_write_bytecode = True
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/chk/680')
import numpy as np, hess, lib681
cx = hess.Ctx('S'); R = cx.R; g = cx.g
d0 = pickle.load(open('/tmp/claude-1000/s/072839315055/scratchpad/x672/inv_1_2.pkl', 'rb')); vecs = d0['vecs']; n = vecs.shape[0]
garr = np.array(g, float); M = lib681.Member('0_1')
bd = np.zeros((n, 14, 128, 128))
for i in range(n):
    nz = np.nonzero(vecs[i])[0]; bd[i] = R.dense(nz, vecs[i][nz].astype(float))
Bp = (bd.transpose(0, 1, 3, 2) / garr[None, :, None, None]).reshape(n, -1) / (-128.0)
PAt = np.zeros((n, n))
for j in range(n):
    W = np.zeros((14, 14, 128, 128)); W[13, :] = bd[j]; W[:, 13] -= bd[j]
    X0, XO = cx.O_of_W(W); PAt[:, j] = Bp @ (0.5 * X0).reshape(-1)
i, j = np.unravel_index(np.abs(M.PAf).argmax(), M.PAf.shape); f = PAt[i, j] / M.PAf[i, j]
print('P A_test antisymmetric: dev %.2e (max %.3e) ; ratio to the tables P A_I at the largest entry: %.12f ; max |P A_test - ratio * P A_I| = %.3e' % (np.abs(PAt + PAt.T).max(), np.abs(PAt).max(), f, np.abs(PAt - f * M.PAf).max()))
L = np.load('/tmp/claude-1000/s/072839315055/scratchpad/chk/681/routeA_lin.npz'); PD = L['PD0']
print('P D - (P D)^t = x * P A_test with x = %.12f ; dev %.3e' % ((PD[i, j] - PD[j, i]) / PAt[i, j], np.abs(PD - PD.T - (PD[i, j] - PD[j, i]) / PAt[i, j] * PAt).max()))
