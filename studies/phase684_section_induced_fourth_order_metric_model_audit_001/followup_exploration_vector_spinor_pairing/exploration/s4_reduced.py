# s4: reduced pairing of the gauge-invariant operator E^j = gamma^{jab} P_a zeta_b at symbol level (cs=+1).
# time leg t, spatial momentum along leg k0; T = {zeta_t = zeta_k0 = 0, sum_b gamma^b zeta_b = 0 over the 12 transverse legs}.
# density Q^{jb} = beta gamma^{j t b} on the 13 non-time legs.
import numpy as np
from lib import *
def run(name,eta,t,k0,betas):
    n=14; g=gammas(eta,1); gr=[eta[a]*g[a] for a in range(n)]; I=np.eye(128)
    sp=[a for a in range(n) if a!=t]; tr=[a for a in sp if a!=k0]
    def tri(j,a,b):
        return gr[j]@gr[a]@gr[b] if len({j,a,b})==3 else np.zeros((128,128),dtype=complex)
    # 12 x projector onto gamma-traceless transverse, embedded in the 13 spatial legs
    Pi=np.zeros((13*128,13*128),dtype=complex)
    for ji,j in enumerate(sp):
        for bi,b in enumerate(sp):
            if j in tr and b in tr:
                Pi[ji*128:(ji+1)*128,bi*128:(bi+1)*128]=12*I*(j==b)-g[j]@gr[b]
    print(name,": (12Pi)^2 = 12 (12Pi) exactly:",abs(Pi@Pi-12*Pi).max()==0," trace Pi =",int(round(np.trace(Pi).real/12)))
    Cn=np.zeros((128,13*128),dtype=complex)      # constraint row j = t at momentum e_k0
    for bi,b in enumerate(sp): Cn[:,bi*128:(bi+1)*128]=tri(t,k0,b)
    Gv=np.zeros((13*128,128),dtype=complex); Gv[sp.index(k0)*128:(sp.index(k0)+1)*128]=I
    print("   constraint kills T and the gauge direction exactly:",abs(Cn@Pi).max()==0,abs(Cn@Gv).max()==0,
          "; rank of constraint =",np.linalg.matrix_rank(Cn)," so constraint surface = T (1408) + gauge (128) = 1536")
    for bname,beta in betas(g,gr):
        Q=np.zeros((13*128,13*128),dtype=complex)
        for ji,j in enumerate(sp):
            for bi,b in enumerate(sp): Q[ji*128:(ji+1)*128,bi*128:(bi+1)*128]=beta@tri(j,t,b)
        ph=None
        for f in (1,1j):
            if abs(f*Q-(f*Q).conj().T).max()==0: ph=f
        if ph is None: print("   beta =",bname,": density not Hermitian for either phase; skipped"); continue
        Q=ph*Q
        rad=abs(Gv.conj().T@Q@Pi).max(); radg=abs(Gv.conj().T@Q@Gv).max()
        QT=Pi.conj().T@Q@Pi
        ew=np.linalg.eigvalsh(Q); sgn=lambda e:(int((e>1e-9).sum()),int((e<-1e-9).sum()),int((abs(e)<=1e-9).sum()))
        ewT=np.linalg.eigvalsh(QT)
        bt=ph*beta@gr[t]
        ident=max(abs(QT-12*c*Pi).max() for c in (1,-1)) if False else None
        # exact identity: on T, Q = (beta gamma^t) x eta^{jj}
        Dg=np.zeros_like(Q)
        for ji,j in enumerate(sp): Dg[ji*128:(ji+1)*128,ji*128:(ji+1)*128]=eta[j]*bt
        print(f"   beta = {bname} (phase {ph}): gauge in radical on constraint surface: {rad==0 and radg==0};"
              f" Q Pi = (beta gamma^t x eta) Pi exactly: {abs(Q@Pi-Dg@Pi).max()==0};"
              f" signature of Q on all 1664 (+,-,0) = {sgn(ew)}; on T (1408; 256 structural zeros) = {sgn(ewT)};"
              f" beta gamma^t eigenvalues: {sorted(set(np.round(np.linalg.eigvalsh(bt),6)))}")
def b131(g,gr): return [('gamma_t',g[13])]
def b77(g,gr):
    eta=[1,-1,-1,-1,-1,-1,-1,1,1,1,1,1,1,-1]; pos=np.eye(128,dtype=complex); neg=np.eye(128,dtype=complex)
    for a in range(14):
        if eta[a]>0: pos=pos@g[a]
        else: neg=neg@g[a]
    return [('product of the 7 plus-square gammas',pos),('product of the 7 minus-square gammas',neg)]
run('(13,1), time = leg 13, momentum along leg 0',np.array([1]*13+[-1]),13,0,b131)
run('(7,7), "time" = leg 0, momentum along leg 1',np.array([1,-1,-1,-1,-1,-1,-1,1,1,1,1,1,1,-1]),0,1,b77)
run('(7,7), "time" = leg 0, momentum along leg 7',np.array([1,-1,-1,-1,-1,-1,-1,1,1,1,1,1,1,-1]),0,7,b77)
