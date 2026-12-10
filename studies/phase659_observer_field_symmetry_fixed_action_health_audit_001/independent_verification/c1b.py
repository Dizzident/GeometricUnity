from an import *
R = sp.Rational
Jx = rotgen((2,3)); Jy = rotgen((3,1)); 
J2 = -(Jx*Jx+Jy*Jy+Jz*Jz)
J2n = np.array(J2, dtype=float)
P = np.ones(NF)
for I in range(4):
    for mu in range(4): P[I*4+mu] = (-1)**((I>0)+(mu>0))
for mu in range(4):
    for (I,J) in pairs: P[16+mu*6+pidx[(I,J)]] = (-1)**((mu>0)+(I>0)+(J>0))
P[40:] = -1
def modes(M, subs, w0):
    dM = M.diff(w)
    A = np.array(M.subs(subs).subs(w,w0).evalf(40), dtype=complex); D = np.array(dM.subs(subs).subs(w,w0).evalf(40), dtype=complex)
    u,s,vh = np.linalg.svd(A)
    N = vh.conj().T[:, s < 1e-9*s.max()]
    Rf = (N.conj().T @ D @ N)*float(w0); Rf=(Rf+Rf.conj().T)/2
    ev,U = np.linalg.eigh(Rf)
    out=[]
    sc = abs(ev).max()
    for e_,u_ in zip(ev,U.T):
        if abs(e_) > 1e-8*sc:
            n = N@u_
            out.append((np.sign(e_), round((n.conj()@(P*n)).real,6), round((n.conj()@J2n@n).real,6), round(np.linalg.norm(n[16:40])**2,4)))
    return N.shape[1], out
for arv,abv,ev in ((1,R(5,3),R(1,3)),(-1,R(5,3),R(1,3)),(1,-2,R(3,2)),(-1,0,0), (R(2,7),R(2,7),R(1,2)), (R(2,7),-R(2,7),R(1,2))):
    M = Mtot(E=1,ar=arv,ab=abv,c1=ev).subs(k,0)
    for Wv in (-2/sp.Integer(1)/arv, 4/sp.Integer(1)/arv):
        if Wv > 0:
            n, out = modes(M, {}, sp.sqrt(Wv))
            print('a_r',arv,'a_b',abv,'eps',ev,'W',Wv,'nullity',n,'physical modes (residue sign, parity, J^2, |omega part|^2):'); [print('     ',o) for o in out]
