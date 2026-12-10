# C3: the draft operator (9.16)/(9.18) at symbol level, reduced to base momentum, 16-sector. Reading R1: flat d, Rarita-Schwinger
# contraction (the only one with the complex property, see c14.out), nu+ coupled to zeta- through  nubar p.zeta- + h.c., no nu kinetic term.
from lib4 import *
def fields(S):
    return dict(chi=S.ex(0,PL),nu=S.ex(1,PL),chip=S.ex(2,PR),lam=S.tr(PR),lamp=S.tr(PL))
def massFP(S,f,m1,m2):
    # m1*B1 + m2*B2 with full traces: B1 = psibar'^m psi_m + chibar' chi/10 ; B2 = (lam'+chi')bar (lam+chi)
    if m1!=0: S.vv(m1,PL,PR,eye(4),hat=False); S.add(m1*R(1,10),f['chip'],eye(4),f['chi'])
    if m2!=0: S.add(m2,f['lamp']+f['chip'],eye(4),f['lam']+f['chi'])
print("== M3a: zeta- with nu+ (draft block), massless")
S=Sys(3); f=fields(S); rs14(S,-1,PR,f['chi']); S.add(1,f['nu'],eye(4),pdot(S,PR))
print("   generic rank deficiency:",gauge_rank(S)); c=show("M3a",S)
print("== M3a': same without nu (pure reduced RS on zeta-): gauge")
S=Sys(3); f=fields(S); rs14(S,-1,PR,f['chi']); print("   generic rank deficiency (gauge parameters, Weyl):",gauge_rank(S))
print("== M3b: zeta+ alone (its partner nu- is absent in the single-handed content): -RS14")
S=Sys(3); f=fields(S); rs14(S,-1,PL,f['chip']); print("   generic rank deficiency:",gauge_rank(S)," -> massless charged helicity-3/2 gauge field: fails the health criteria as content")
print("== M3c: both chiralities -RS14 with full traces, constant invariant mass m1*B1+m2*B2, no nu")
for m1,m2 in ((4,-4),(-4,4),(4,0),(4,4),(4,-2)):
    S=Sys(3); f=fields(S); rs14(S,-1,PR,f['chi']); rs14(S,-1,PL,f['chip']); massFP(S,f,m1,m2)
    gr=gauge_rank(S); print(f"   m1={m1} m2={m2}: generic rank deficiency {gr}")
    if gr==0: show(f"M3c m1={m1} m2={m2}",S,verbose=(m2==-m1))
print("== M3d: M3c (m1=-m2) plus single-handed nu+ with the draft coupling nubar p.zeta- (no nu kinetic term)")
for m1,m2,cn in ((4,-4,1),(-4,4,1),(4,-4,R(1,3))):
    S=Sys(3); f=fields(S); rs14(S,-1,PR,f['chi']); rs14(S,-1,PL,f['chip']); massFP(S,f,m1,m2); S.add(cn,f['nu'],eye(4),pdot(S,PR))
    gr=gauge_rank(S); print(f"   m1={m1} m2={m2} c_nu={cn}: generic rank deficiency {gr}")
    if gr==0: show("M3d",S)
print("== M3e: M3c (m1=-m2) plus nu+ with its own kinetic term (the 'other version' with a lower-right block), nu decoupled or draft-coupled")
for m1,cn in ((4,0),(-4,0),(4,1),(-4,1)):
    S=Sys(3); f=fields(S); rs14(S,-1,PR,f['chi']); rs14(S,-1,PL,f['chip']); massFP(S,f,m1,-m1); S.add_real(1,f['nu'],pslash,f['nu'])
    if cn: S.add(cn,f['nu'],eye(4),pdot(S,PR))
    show(f"M3e m1={m1} c_nu={cn}",S,verbose=False)
