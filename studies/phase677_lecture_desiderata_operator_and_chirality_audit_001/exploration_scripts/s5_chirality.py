"""x678 s5: chirality bookkeeping (exact, combinatorial). Rules (each verified in s2/s4):
 d_A, d_A^*, Hodge star, identity: preserve the Om-chirality of the spinor index;
 every equivariant map Lam^2(x)S -> Lam^1(x)S (all spinor Shiab members), and F ^ shiab_0: FLIP (for even F, e.g. Riemann-type);
 Clifford contraction: flip.  varpi blocks: parity left free and solved for."""
import itertools
FLIP, KEEP = -1, +1
# eq 9.16 as printed (phase669 transcription): rows (zbar-, zbar+, nbar-, nbar+), columns (z+, z-, n+, n-)
# first-order entries: (row field,row label, col field, col label, parity of the differential operator)
deriv = [("z", -1, "z", -1, FLIP),   # row1 col2: * shiab (d0 + varpi+-)
         ("z", -1, "n", -1, KEEP),   # row1 col4: d0 + varpi+-
         ("z", +1, "z", +1, FLIP),   # row2 col1: * shiab (d0 + varpi-+)
         ("z", +1, "n", +1, KEEP),   # row2 col3: d0 + varpi-+
         ("n", -1, "z", -1, KEEP),   # row3 col2: -d0^* - varpibar+-^*
         ("n", +1, "z", +1, KEEP)]   # row4 col1: -d0^* - varpibar-+^*
# zeroth-order entries: (row field,row label,col field,col label, extra parity besides varpi, varpi block name)
zeroth = [("z", -1, "z", +1, FLIP, "++"), ("z", -1, "n", +1, KEEP, "++"), ("z", +1, "z", -1, FLIP, "--"), ("z", +1, "n", -1, KEEP, "--"),
          ("n", -1, "z", +1, KEEP, "++"), ("n", +1, "z", -1, KEEP, "--"),
          ("z", -1, "z", -1, FLIP, "+-"), ("z", -1, "n", -1, KEEP, "+-"), ("z", +1, "z", +1, FLIP, "-+"), ("z", +1, "n", +1, KEEP, "-+"),
          ("n", -1, "z", -1, KEEP, "+-"), ("n", +1, "z", +1, KEEP, "-+")]
print("eq 9.16 label conventions: column chirality of zeta_l = a*l, of nu_l = b*l; equation chirality of row zetabar_r = u*r, nubar_r = w*r")
good = []
for a, b, u, w in itertools.product((1, -1), repeat=4):
    col = {"z": a, "n": b}; row = {"z": u, "n": w}
    ok = all(row[rf] * rl == par * col[cf] * cl for (rf, rl, cf, cl, par) in deriv)
    par_v = {}
    coherent = True
    if ok:
        for (rf, rl, cf, cl, par, blk) in zeroth:
            need = (row[rf] * rl) * par * (col[cf] * cl)     # parity varpi block must have
            if par_v.setdefault(blk, need) != need: coherent = False
    print("  a=%+d b=%+d u=%+d w=%+d : first-order entries consistent: %-5s %s" % (a, b, u, w, ok,
          ("| varpi parities %s coherent: %s" % ({k: ("odd(flip)" if v == FLIP else "even(keep)") for k, v in par_v.items()}, coherent)) if ok else ""))
    if ok: good.append((a, b, u, w))
print("consistent conventions:", good)
print("  uniform label rule for zeta and nu columns (a == b) among them:", [g for g in good if g[0] == g[1]])
print("  uniform bar rule (u == w) among them:", [g for g in good if g[2] == g[3]])
print("  => in every consistent convention the nu labels follow the rule OPPOSITE to the zeta labels (b = -a, w = -u).")
print("  link-off first-order pairing in a consistent convention: zeta of chirality a*l with nu of chirality b*l = -(a*l): halves {zeta-,nu+}, {zeta+,nu-}.")
print()
print("Field assignment (UCSD 2025; draft L3295, L3540, eq 11.6): nu in S+ (zero-forms), zeta in S- (one-forms).")
def system(name, eqs):
    print(" ", name)
    tot = {}
    for eq, terms in eqs.items():
        for (label, fld, par, order) in terms:
            ch = par * {"zeta": -1, "nu": +1}[fld]
            tot.setdefault((eq, ch), []).append("%s[%s]" % (label, order))
    for (eq, ch), ts in sorted(tot.items()):
        print("     %s, chirality %+d component: %s" % (eq, ch, "  +  ".join(ts)))
system("eq 9.18 read literally (phase673):  E_j = shiab d zeta + d nu ;  E_nu = d^* zeta",
       {"E_zeta": [("shiab d zeta", "zeta", FLIP, "1st"), ("d nu", "nu", KEEP, "1st")], "E_nu": [("d^* zeta", "zeta", KEEP, "1st")]})
system("Oxford OX:576+579 / draft 10.9 with identity leg, F even:  E_j = shiab d zeta + k1 *zeta + k2 *d nu + s F^shiab nu ;  E_nu = d^* zeta + c nu",
       {"E_zeta": [("shiab d zeta", "zeta", FLIP, "1st"), ("k2 * d nu", "nu", KEEP, "1st"), ("k1 * zeta", "zeta", KEEP, "0th"), ("F^shiab nu", "nu", FLIP, "0th")],
        "E_nu": [("d^* zeta", "zeta", KEEP, "1st"), ("c nu", "nu", KEEP, "0th")]})
print("  reading: with only {zeta-, nu+} present, the literal 9.18 system closes (896+64 equations of definite chirality for 896+64 unknowns);")
print("  the Oxford system adds the algebraic equations  k1 zeta + s F^shiab nu = 0 (chirality -) and c nu = 0 (chirality +):")
print("  for k1 c != 0 they force nu = 0 = zeta on the chiral half. All three zeroth-order terms are cross terms to the other half {zeta+, nu-}.")
