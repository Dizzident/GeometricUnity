# C2 compensator assignments (16-sector, base momentum).
from d4_draft import fields, massFP
from lib4 import *
print("== (A) nu+ as compensator of d(eps+) on zeta+: -RS14 both chiralities, mass m1*B1 only, coupling nubar p.zeta-")
S=Sys(3); f=fields(S); rs14(S,-1,PR,f['chi']); rs14(S,-1,PL,f['chip']); massFP(S,f,4,0); S.add(1,f['nu'],eye(4),pdot(S,PR))
print("   generic rank deficiency (gauge):",gauge_rank(S)," -> nu is pure gauge (eaten); unitary gauge = same model without nu:")
S=Sys(3); f=fields(S); rs14(S,-1,PR,f['chi']); rs14(S,-1,PL,f['chip']); massFP(S,f,4,0); c=show("   (A) unitary gauge",S,verbose=False); print("        hel1/2:",[d[3] for d in c['desc'] if d[0]=='1/2'])
print("   with nu kinetic term added the gauge symmetry is gone:")
S=Sys(3); f=fields(S); rs14(S,-1,PR,f['chi']); rs14(S,-1,PL,f['chip']); massFP(S,f,4,0); S.add(1,f['nu'],eye(4),pdot(S,PR)); S.add_real(1,f['nu'],pslash,f['nu']); print("   rank deficiency:",gauge_rank(S))
print("== (C) mirror of (B): tau compensator of d(eps+) on zeta+ : zeta+ = -RS14 with trace tau' kept, zeta- traceless (chi=-lambda) with the unique 14D word, 832 pairing; nu free")
S=Sys(3); f=fields(S); lam=f['lam']; lp=f['lamp']; chip=f['chip']; nu=f['nu']
rs14(S,-1,PL,chip); w1(S,-1,PR,-lam); S.add_real(1,nu,pslash,nu)
S.vv(4,PL,PR,eye(4)); S.add(4*R(1,4),lp,eye(4),lam); S.add(-4*R(1,10),chip,eye(4),lam)   # mirror of mass832 (kap=+1): (lam'/4 - chi'/10)bar lam
c=show("   (C)",S)
