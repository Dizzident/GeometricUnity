# s1: the recorded 1920-component symbol (Phase673 STUDY.md sec.2; same blocks as the phase683 verifier's Op.symbol), exact.
#  (a) on zeta_b = P_b eps, nu = 0 the output is (0, P.P eps)                     [exact integer identity]
#  (b) rank of the recorded symbol at integer momenta: full off the null cone     [exact: rank mod p is a lower bound]
#  (c) rank of the zeta-zeta block alone: 1792 - 128                              [exact: lower bound mod p + explicit kernel]
#  (d) one-coefficient variant E_nu = gamma^{ab} d_a zeta_b: rank 1920 - 128
import sys, numpy as np
from lib import *
def build(eta,cs,Pv,variant='recorded'):
    n=14; g=gammas(eta,cs); gu=[cs*eta[a]*g[a] for a in range(n)]; I=np.eye(128)
    S=np.zeros((1920,1920),dtype=complex)
    for j in range(n):
        for b in range(n):
            if b==j: continue
            acc=np.zeros((128,128),dtype=complex)
            for a in range(n):
                if a==j or a==b or Pv[a]==0: continue
                acc+=Pv[a]*(g[j]@gu[a]@gu[b])
            S[j*128:(j+1)*128,b*128:(b+1)*128]=acc
        S[j*128:(j+1)*128,1792:]=Pv[j]*I
    for a in range(n):
        if variant=='recorded': S[1792:,a*128:(a+1)*128]=eta[a]*Pv[a]*I
        elif variant=='gammatrace':          # gamma^{ab} P_a zeta_b = sum_{a != b} gu^a gu^b P_a zeta_b
            acc=np.zeros((128,128),dtype=complex)
            for c in range(n):
                if c!=a and Pv[c]!=0: acc+=Pv[c]*(gu[c]@gu[a])
            S[1792:,a*128:(a+1)*128]=acc
    return S,g
SIG={'(7,7)':[1,-1,-1,-1,-1,-1,-1,1,1,1,1,1,1,-1],'(13,1)':[1]*13+[-1],'(14,0)':[1]*14}
rng=np.random.default_rng(689)
for name,eta in SIG.items():
    eta=np.array(eta)
    for cs in (1,-1):
        Pv=rng.integers(-3,4,size=14); P2=int((eta*Pv*Pv).sum())
        S,g=build(eta,cs,Pv)
        V=np.zeros((1920,128),dtype=complex)
        for b in range(14): V[b*128:(b+1)*128]=Pv[b]*np.eye(128)
        out=S@V; top=abs(out[:1792]).max(); bot=abs(out[1792:]-P2*np.eye(128)).max()
        line=f"{name} cs={cs:+d} P.P={P2:4d}: (a) |E_j|={top:.0f} |E_nu - P.P eps|={bot:.0f}"
        if cs==1 or name=='(13,1)':
            r=rank_mod(tomod(S)); rz=rank_mod(tomod(S[:1792,:1792]))
            S2,_=build(eta,cs,Pv,'gammatrace'); assert abs(S2@V).max()==0; r2=rank_mod(tomod(S2))
            line+=f" (b) rank recorded={r} (c) rank zeta-block={rz} (kernel>=128 explicit) (d) rank gamma-trace variant={r2}"
        print(line,flush=True)
# null momentum: rank drops
eta=np.array(SIG['(13,1)']); Pv=np.zeros(14,dtype=int); Pv[0]=3; Pv[1]=4; Pv[13]=5
S,g=build(eta,1,Pv); print("(13,1) null momentum (3,4,0..,5): rank recorded =",rank_mod(tomod(S)))
