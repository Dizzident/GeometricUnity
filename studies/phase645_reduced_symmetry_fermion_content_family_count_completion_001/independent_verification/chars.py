# Independent character-level check. Weights stored doubled (ints). Coordinates: internal 0..r-1, Lorentz last two.
from itertools import product, permutations, combinations
from collections import Counter
from fractions import Fraction as Fr

def spinor(m, parity):  # parity 0: even # of minus signs
    return Counter({w:1 for w in product((1,-1),repeat=m) if sum(1 for x in w if x<0)%2==parity})
def vector(m):
    c=Counter()
    for k in range(m):
        for s in (2,-2):
            w=[0]*m; w[k]=s; c[tuple(w)]+=1
    return c
def tensor(a,b):
    c=Counter()
    for w1,m1 in a.items():
        for w2,m2 in b.items():
            c[tuple(x+y for x,y in zip(w1,w2))]+=m1*m2
    return c
def ext(V,k):   # character of Lambda^k of a multiplicity-free-or-not weight list
    ws=[w for w,m in V.items() for _ in range(m)]
    c=Counter(); n=len(ws[0])
    for S in combinations(range(len(ws)),k):
        c[tuple(sum(ws[i][j] for i in S) for j in range(n))]+=1
    return c
def perm_sign(p):
    s=1; p=list(p)
    for i in range(len(p)):
        while p[i]!=i:
            j=p[i]; p[i],p[j]=p[j],p[i]; s=-s
    return s
def weylD(r):
    if r==1: return [((0,),(1,),1)]
    out=[]
    for p in permutations(range(r)):
        sg=perm_sign(p)
        for signs in product((1,-1),repeat=r):
            if sum(1 for x in signs if x<0)%2==0: out.append((p,signs,sg))
    return out
def act(el,w):
    p,signs,_=el; return tuple(signs[i]*w[p[i]] for i in range(len(w)))
def dominantD(w):
    r=len(w)
    if r==1: return True
    return all(w[i]>=w[i+1] for i in range(r-1)) and w[r-2]+w[r-1]>=0
def decompose(chi, r):
    """chi on D_r (internal) x D_2 (Lorentz): Racah-Speiser alternating sum, product Weyl group."""
    Wi=weylD(r) if r>0 else [((),(),1)]; Wl=weylD(2)
    rho_i=tuple(2*(r-1-i) for i in range(r)); rho_l=(2,0)
    res={}
    for lam in chi:
        li,ll=lam[:r],lam[r:]
        if not ((r==0 or dominantD(li)) and dominantD(ll)): continue
        tot=0
        for ei in Wi:
            wi=tuple(a-b for a,b in zip(act(ei,tuple(a+b for a,b in zip(li,rho_i))),rho_i)) if r>0 else ()
            for el in Wl:
                wl=tuple(a-b for a,b in zip(act(el,tuple(a+b for a,b in zip(ll,rho_l))),rho_l))
                tot+=ei[2]*el[2]*chi.get(wi+wl,0)
        if tot: res[lam]=tot
    return res
def dimD(l):  # Weyl dimension formula D_r, doubled weights
    r=len(l)
    if r==0: return 1
    if r==1: return 1
    rho=[2*(r-1-i) for i in range(r)]; x=[a+b for a,b in zip(l,rho)]
    num=den=1
    for i in range(r):
        for j in range(i+1,r):
            num*=(x[i]-x[j])*(x[i]+x[j]); den*=(rho[i]-rho[j])*(rho[i]+rho[j])
    assert num%den==0; return num//den
def name(lam,r):
    li,ll=lam[:r],lam[r:]
    j1=Fr(ll[0]+ll[1],4); j2=Fr(ll[0]-ll[1],4)
    return (f"({j1},{j2})", f"dim{dimD(li)}{list(Fr(x,2) for x in li)}".replace("Fraction",""), int((2*j1+1)*(2*j2+1))*dimD(li))
def show(title,chi,r):
    d=decompose(chi,r); tot=0
    print(title, " total dim", sum(chi.values()))
    for lam,m in sorted(d.items(), key=lambda t:(-t[0][r],t[0])):
        lo,inn,dm=name(lam,r); tot+=m*dm
        print(f"   {m} x {lo:10s} ; hw {tuple(str(Fr(x,2)) for x in lam[:r])}  internal dim {dimD(lam[:r])}   [{dm}]")
    assert tot==sum(chi.values()), (tot,sum(chi.values()))
    return d

def count_basic(d,r,par_int):
    """multiplicity of (1/2,0) x Delta(par_int) and of (1/2,0) x Delta(other)"""
    L=(1,1)
    def hw(par):
        w=[1]*r
        if par==1 and r>0: w[-1]=-1
        return tuple(w)
    return d.get(hw(par_int)+L,0), d.get(hw(1-par_int)+L,0)

if __name__=="__main__":
    for n in (0,2,6,8,10,14):
        r=n//2; m=r+2
        print("="*30,"internal dim",n,"total",n+4)
        Sp,Sm,V=spinor(m,0),spinor(m,1),vector(m)
        d0=show("nu+ = S+",Sp,r)
        d1=show("zeta- = V x S-",tensor(V,Sm),r)
        # split tangent / normal
        Vt=Counter({w:1 for w in V if any(w[r:])}); Vn=Counter({w:1 for w in V if any(w[:r])})
        dt=show("  tangent part V4 x S-",tensor(Vt,Sm),r)
        if r: dn=show("  normal part Vn x S-",tensor(Vn,Sm),r)
        a=count_basic(d0,r,0); b=count_basic(d1,r,0)
        print(f"  ** (1/2,0;Delta_even): {a[0]}+{b[0]} = {a[0]+b[0]} ;  (1/2,0;Delta_odd): {a[1]+b[1]}")
        # same-chirality alternative
        b2=count_basic(decompose(tensor(V,Sp),r),r,0)
        print(f"  ** alt (nu+,zeta+): (L;even) {a[0]+b2[0]}, (L;odd) {a[1]+b2[1]}")
        if n in (2,6,10):
            for k in range(0,7):
                if k>n+4: break
                ch=tensor(ext(V,k),Sp if k%2==0 else Sm)
                c=count_basic(decompose(ch,r),r,0)
                pred=min(k,4)+1
                print(f"  k={k}: (L;Delta_even) mult {c[0]}, (L;Delta_odd) {c[1]}; min(k,4)+1={pred}; refined #{{a: max(0,k-n)<=a<=min(k,4)}}={min(k,4)-max(0,k-n)+1}")
