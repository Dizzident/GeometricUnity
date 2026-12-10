# x665 14D part: exact integer arithmetic on 128x128 gammas of Cl(7,7). Ranks: mod two primes (lower bounds for the
# rational rank) matched against analytic kernels (upper bounds) -> exact where they agree.
import numpy as np, itertools, sympy
sx=np.array([[0,1],[1,0]],dtype=np.int64); eps=np.array([[0,1],[-1,0]],dtype=np.int64)
sz=np.array([[1,0],[0,-1]],dtype=np.int64); I2=np.eye(2,dtype=np.int64)
def kron(*ms):
    r=np.array([[1]],dtype=np.int64)
    for m in ms: r=np.kron(r,m)
    return r
G=[];eta=[]
for j in range(7):
    G.append(kron(*([sz]*j+[sx]+[I2]*(6-j)))); eta.append(1)
    G.append(kron(*([sz]*j+[eps]+[I2]*(6-j)))); eta.append(-1)
N=128; Id=np.eye(N,dtype=np.int64); D=14
chi=Id.copy()
for g in G: chi=chi@g
d=np.diag(chi); ip=[i for i in range(N) if d[i]==1]; im=[i for i in range(N) if d[i]==-1]
Gu=[eta[a]*G[a] for a in range(D)]
C=Id.copy()
for a in range(D):
    if np.array_equal(G[a],-G[a].T): C=C@G[a]
s=1 if np.array_equal(C@G[0],G[0].T@C) else -1
assert all(np.array_equal(C@G[a],s*G[a].T@C) for a in range(D))
assert not C[np.ix_(ip,ip)].any() and not C[np.ix_(im,im)].any()
print("setup: Cl(7,7), C G_a = s G_a^T C, s =",s,"; C pairs S+ with S- only")
def rank_mod(M,p):
    M=np.array(M,dtype=np.int64)%p; r=0; rows,cols=M.shape
    for c in range(cols):
        piv=np.nonzero(M[r:,c])[0]
        if len(piv)==0: continue
        pr=r+piv[0]
        if pr!=r: M[[r,pr]]=M[[pr,r]]
        inv=pow(int(M[r,c]),p-2,p); M[r]=(M[r]*inv)%p
        nzr=np.nonzero(M[:,c])[0]; nzr=nzr[nzr!=r]
        if len(nzr): M[nzr]=(M[nzr]-np.outer(M[nzr,c],M[r]))%p
        r+=1
        if r==rows: break
    return r
PR1,PR2=2147483647,2147483629
def rk(M):
    a=rank_mod(M,PR1); b=rank_mod(M,PR2); return a if a==b else (a,b)
def blk(f): return np.block([[f(a,b) for b in range(D)] for a in range(D)])
def idx(ch): return [a*N+i for a in range(D) for i in ch]
def ps(p): return sum(p[a]*Gu[a] for a in range(D))       # pslash, p lower
def psq(p): return sum(eta[a]*p[a]*p[a] for a in range(D))
p=np.array([2,1,-1,3,1,-2,1,1,2,-1,1,3,-2,1],dtype=np.int64); pu=np.array([eta[a]*p[a] for a in range(D)])
print("generic covector p^2 =",psq(p))
P=ps(p)
Sh=np.vstack([G[a] for a in range(D)])          # shift embedding eta -> Gamma_a eta
Gg=np.vstack([p[a]*Id for a in range(D)])       # derivative gauge eps -> p_a eps
Tr=np.hstack([Gu[a] for a in range(D)])         # Gamma-trace
Pn=Sh@Tr                                         # 14 * P_trace
# ---------- C1(i) mass words
B1=blk(lambda a,b: (eta[a]*C if a==b else 0*C)); B2=Tr.T@C@Tr; B1h=14*B1-B1@Pn   # 14 * B1(1-P): traceless pairing
zm,zp=idx(im),idx(ip)
r=lambda M,ro,co: M[np.ix_(ro,co)]
print("== C1(i) mass words; trace-shift on zeta+ only (delta zeta+_a = Gamma_a eta, eta in S-)")
Shp=Sh[np.ix_(zp,im)]; Shm=Sh[np.ix_(zm,ip)]
for nm,B in (("B1 = eta x C (full contraction)",B1),("B2 = trace-trace (tau-tau')",B2),("B1(1-P) = 832-832' pairing",B1h)):
    X=r(B,zm,zp)
    print(f"  {nm}: nonzero {X.any()}; invariant under shift of zeta+: {not (X@Shp).any()}; under shift of zeta-: {not (Shm.T@X).any()}; rank {rk(X)}")
nt=(C@Tr)[np.ix_(ip,zp)]                         # nu^T C Gamma.zeta+
print("  nu-tau' word nu^T C Gamma.zeta+: nonzero",nt.any(),"; invariant under shift of zeta+:",not (nt@Shp).any())
print("  nu-tau word nu^T C Gamma.zeta- (S+ x S+): identically zero:",not (C@Tr)[np.ix_(ip,zm)].any())
print("  => invariant mass words: 3 before, 1 after (832-832' only); nu-tau' and tau-tau' are forbidden by the shift")
# ---------- kinetic words
W={"W1 zeta_a C pslash zeta^a":blk(lambda a,b: (eta[a]*C@P if a==b else 0*C)),
   "W2 (Gamma.zeta) C p.zeta":blk(lambda a,b: s*C@Gu[a]*pu[b]),
   "W3 (p.zeta) C Gamma.zeta":blk(lambda a,b: pu[a]*C@Gu[b]),
   "W4 (Gamma.zeta) C pslash Gamma.zeta":blk(lambda a,b: s*C@Gu[a]@P@Gu[b])}
def inv_space(words,ro,co,rightmaps,leftmaps):
    vecs=[]
    for nm,Wm in words.items():
        X=r(Wm,ro,co); parts=[(X@Rm).ravel() for Rm in rightmaps]+[(Lm.T@X).ravel() for Lm in leftmaps]
        vecs.append(np.concatenate(parts) if parts else np.zeros(1,dtype=np.int64))
    V=np.array(vecs,dtype=object); Gm=sympy.Matrix(len(vecs),len(vecs),lambda i,j:int(V[i]@V[j]))
    return Gm.nullspace()
def indep(words,ro,co):
    V=np.array([r(Wm,ro,co).ravel() for Wm in words.values()],dtype=object)
    return sympy.Matrix(len(V),len(V),lambda i,j:int(V[i]@V[j])).rank()
for lab,ch,opp in (("zeta+ x zeta+",ip,im),("zeta- x zeta-",im,ip)):
    z=idx(ch); S_=Sh[np.ix_(z,opp)]; G_=Gg[np.ix_(z,ch)]
    n0=indep(W,z,z)
    a=inv_space(W,z,z,[S_],[S_]); b=inv_space(W,z,z,[G_],[G_]); c=inv_space(W,z,z,[S_,G_],[S_,G_])
    print(f"== kinetic bilinear words on {lab}: independent {n0}; shift-invariant {len(a)} {[list(v.T) for v in a]}; d(eps)-invariant {len(b)} {[list(v.T) for v in b]}; both {len(c)}")
# cross chirality kinetic zeta+ x zeta- vanish
print("   kinetic words zeta+ x zeta- all vanish:",not any(r(Wm,zp,zm).any() for Wm in W.values()))
# nu couplings: V1 = nu^T C p.zeta ; V2 = nu^T C pslash Gamma.zeta
V={"V1 nu C p.zeta":np.hstack([pu[b]*C for b in range(D)]),"V2 nu C pslash Gamma.zeta":C@P@Tr}
print("== nu+ kinetic couplings: with zeta+ nonzero:",[bool(v[np.ix_(ip,zp)].any()) for v in V.values()]," with zeta- nonzero:",[bool(v[np.ix_(ip,zm)].any()) for v in V.values()])
a=inv_space(V,ip,zm,[Shm],[]); b=inv_space(V,ip,zm,[Gg[np.ix_(zm,im)]],[])
print("   nu+ x zeta-: independent",indep(V,ip,zm),"; invariant under shift of zeta-:",len(a),[list(v.T) for v in a],"; under d(eps-):",len(b),[list(v.T) for v in b])
print("   nu+ C pslash nu+ nonzero:",(C@P)[np.ix_(ip,ip)].any())
# ---------- C3 symbol of the draft operator: (zeta,nu) -> ( alpha*Gamma^b(p_a zeta_b - p_b zeta_a) + beta*Gamma_a Gamma^{bc} p_b zeta_c + p_a nu , -p.zeta )
def Rop(p,al,be):
    pu=[eta[a]*p[a] for a in range(D)]; P=ps(p)
    return blk(lambda a,c: al*(p[a]*Gu[c]-(P if a==c else 0*Id))+be*G[a]@(P@Gu[c]-pu[c]*Id))
def full(p,al,be,zch,nch):
    Rm=Rop(p,al,be); zo=idx(ip if zch is im else im)   # output chirality flips
    pcol=np.vstack([p[a]*Id for a in range(D)]); prow=np.hstack([eta[a]*p[a]*Id for a in range(D)])
    top=np.hstack([Rm[np.ix_(zo,idx(zch))],pcol[np.ix_(zo,nch)]])
    bot=np.hstack([-prow[np.ix_(zch,idx(zch))],np.zeros((64,64),dtype=np.int64)])
    return np.vstack([top,bot])
pnull=np.array([1,1,0,0,0,0,0,0,0,0,0,0,0,0],dtype=np.int64); assert psq(pnull)==0
pbase=np.array([5,0,0,3,0,0,0,0,0,0,0,0,0,0],dtype=np.int64)
print("== C3 symbol. Readings of the Clifford contraction Omega^2(S)->Omega^1(S): two-parameter (alpha,beta); Rarita-Schwinger = (1,-1)")
prow=np.hstack([pu[a]*Id for a in range(D)])
for al,be,nm in ((1,-1,"RS Gamma^{abc}"),(1,0,"alpha only"),(0,1,"beta only"),(1,2,"generic")):
    Rm=Rop(p,al,be)
    divfree=not (prow@Rm).any(); kills_gauge=not (Rm@Gg).any()
    Rz=Rm[np.ix_(zp,zm)]
    print(f"  [{nm}] complex property (p.R=0): {divfree}; R d(eps)=0: {kills_gauge}; R(Gamma eta)=0: {not (Rm@Sh).any()}; R(1-P)=R (trace-blind): {not (Rm@Pn).any()}; P R=0 (image traceless): {not (Pn@Rm).any()};"
          f" rank R on zeta- (896) generic p: {rk(Rz)}, null p: {rk(Rop(pnull,al,be)[np.ix_(zp,zm)])}")
    for zch,nch,lab in ((im,ip,"zeta- with nu+"),(im,im,"zeta- with nu- (wrong handedness)")):
        if zch is im and nch is im:
            # nu- would enter Lambda^1 S- : not the same output space as R zeta- ; coupling absent by equivariance
            continue
        Fg=full(p,al,be,zch,nch); Fn=full(pnull,al,be,zch,nch); Fb=full(pbase,al,be,zch,nch)
        print(f"     full symbol on {lab} (960x960): rank generic p {rk(Fg)}; base timelike p {rk(Fb)}; null p {rk(Fn)}")
print("   handedness: p_a nu lies in Lambda^1 x S(chirality of nu); R zeta- lies in Lambda^1 x S+ : so nu+ couples to zeta-, nu- to zeta+ [equivariance]")
# ---------- C5 gradings
print("== C5 involutions generated by chirality X, form parity F, trace grading T on {nu+,nu-,tau,tau',832,832'}")
# eigenvalues: X on spinor index: nu+ +, nu- -, tau (trace of zeta-) -, tau' +, 832 -, 832' + ; F: 0-forms +, 1-forms - ; T: traceless/0-form +, trace -
pieces=["nu+","nu-","tau","tau'","832","832'"]
X=dict(zip(pieces,[1,-1,-1,1,-1,1])); F=dict(zip(pieces,[1,1,-1,-1,-1,-1])); T=dict(zip(pieces,[1,1,-1,-1,1,1]))
kept={"nu+","tau","832","832'"}; hit=[]
for a,b,c,sg in itertools.product((0,1),(0,1),(0,1),(1,-1)):
    fix={q for q in pieces if sg*X[q]**a*F[q]**b*T[q]**c==1}
    print(f"   {'+' if sg>0 else '-'} X^{a} F^{b} T^{c}: fixed set {sorted(fix)}")
    if fix==kept: hit.append((a,b,c,sg))
print("   kept content is the fixed set of one of the 16:",bool(hit),hit)
print("   intrinsic Spin(7,7) type: nu+ ~ tau ~ S+ ; nu- ~ tau' ~ S- : removed set = S- isotypic component = {nu-, Gamma_a nu-}; kept spin-1/2 = {nu+, Gamma_a nu+}")
A=Sh  # eta -> Gamma_a eta : S- -> trace part of Lambda^1 S+
print("   check Gamma_a(S-) = trace part of Lambda^1 x S+ (tau' slot): rank",rk(Sh[np.ix_(zp,im)]),"; P fixes it:",np.array_equal(Pn@Sh,14*Sh))
