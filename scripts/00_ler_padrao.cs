// SKILL EXECUTIVO REVIT — Estudo do projeto padrão: leitura completa (SOMENTE LEITURA, sem transação)
// send_code_to_revit · transactionMode "none"  (no suplemento: menu "Estudo do projeto padrão")
// Camada 1 da "Regra de análise do projeto padrão": grava em JSON tudo o que a API mostra do navegador, de cada vista e de
// cada folha, para virar as fichas (Elemento, Posicionamento, Texto, Cor, Identidade, Família, Referência). Não altera nada
// no modelo e não salva o arquivo.
// parameters[0] = pasta de saída (vazio = "<pasta do .rvt>\padrao_<nome do arquivo>")
// parameters[1] = o que ler, separado por ";": navegador | vistas | folhas | tudo   (vazio = tudo)
// parameters[2] = filtro de nomes das vistas/folhas: termos separados por "|" (qualquer um), sem acento e sem maiúsculas;
//                 "!TERMO" exclui; nas folhas vale o número ou o nome  (vazio = todas)
// parameters[3] = opções, separadas por ";": parametros (todos os parâmetros de instância de todos os elementos; padrão:
//                 só nas anotações) | ocultos (procura, um a um, elementos do modelo ocultos em cada vista; mais lento)
// Saída: navegador.json, tipos.json, vistas\<Id> <nome>.json, folhas\<número> <nome>.json, resumo.txt
// Medidas: "m" = metros do modelo; "mm" = milímetros no papel (vista: a partir do canto inferior esquerdo do recorte;
//          folha: a partir da origem da folha e, em "carimbo_mm", da origem do carimbo).
// Projeto grande pelo MCP (limite de 80 s): rode por partes (navegador; depois vistas com filtro; depois folhas).
var t0 = DateTime.Now;
Func<int, string> P = i => parameters != null && parameters.Length > i ? ((parameters[i] as string) ?? "").Trim() : "";
var pastaArg = P(0); var oQue = P(1).ToLowerInvariant(); var filtro = P(2); var opcoes = P(3).ToLowerInvariant();
if (oQue == "" || oQue.Contains("tudo")) oQue = "navegador;vistas;folhas";
bool todosParametros = opcoes.Contains("parametros"), procurarOcultos = opcoes.Contains("ocultos");
var ci = System.Globalization.CultureInfo.InvariantCulture;
const double FT = 0.3048;

string pasta = pastaArg;
if (pasta == "") {
    var baseDir = string.IsNullOrEmpty(document.PathName) ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) : System.IO.Path.GetDirectoryName(document.PathName);
    pasta = System.IO.Path.Combine(baseDir, "padrao_" + System.IO.Path.GetFileNameWithoutExtension(document.Title));
}
System.IO.Directory.CreateDirectory(pasta);

// ---------- utilitários
string SemAcento(string s) {
    if (s == null) return "";
    var n = s.Normalize(System.Text.NormalizationForm.FormD); var sb = new System.Text.StringBuilder();
    foreach (var c in n) if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(c);
    return sb.ToString().ToUpperInvariant();
}
bool PassaFiltro(params string[] nomes) {
    if (filtro == "") return true;
    var alvo = string.Join(" ", nomes.Select(SemAcento));
    var termos = filtro.Split('|').Select(x => x.Trim()).Where(x => x != "").ToList();
    var inc = termos.Where(x => !x.StartsWith("!")).Select(SemAcento).ToList();
    var exc = termos.Where(x => x.StartsWith("!")).Select(x => SemAcento(x.Substring(1))).ToList();
    if (exc.Any(x => alvo.Contains(x))) return false;
    return inc.Count == 0 || inc.Any(x => alvo.Contains(x));
}
string Arquivo(string s) {
    foreach (var c in System.IO.Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
    return s.Length > 90 ? s.Substring(0, 90) : s;
}
string Esc(string s) {
    var sb = new System.Text.StringBuilder("\"");
    foreach (var c in s) {
        if (c == '"') sb.Append("\\\""); else if (c == '\\') sb.Append("\\\\"); else if (c == '\n') sb.Append("\\n");
        else if (c == '\r') sb.Append("\\r"); else if (c == '\t') sb.Append("\\t"); else if (c < 32) sb.Append("\\u" + ((int)c).ToString("x4"));
        else sb.Append(c);
    }
    return sb.Append('"').ToString();
}
void Json(System.Text.StringBuilder sb, object o, int nivel) {
    var ind = new string(' ', nivel * 2);
    if (o == null) { sb.Append("null"); return; }
    if (o is string s) { sb.Append(Esc(s)); return; }
    if (o is bool b) { sb.Append(b ? "true" : "false"); return; }
    if (o is double d) { sb.Append(double.IsNaN(d) || double.IsInfinity(d) ? "null" : Math.Round(d, 4).ToString(ci)); return; }
    if (o is int || o is long) { sb.Append(Convert.ToInt64(o).ToString(ci)); return; }
    if (o is Dictionary<string, object> dic) {
        if (dic.Count == 0) { sb.Append("{}"); return; }
        sb.Append("{\n"); int k = 0;
        foreach (var kv in dic) { sb.Append(ind + "  " + Esc(kv.Key) + ": "); Json(sb, kv.Value, nivel + 1); sb.Append(++k < dic.Count ? ",\n" : "\n"); }
        sb.Append(ind + "}"); return;
    }
    if (o is System.Collections.IEnumerable en) {
        var lista = en.Cast<object>().ToList();
        if (lista.Count == 0) { sb.Append("[]"); return; }
        bool simples = lista.All(x => x == null || x is double || x is int || x is long || x is bool);
        if (simples) { sb.Append("["); for (int i = 0; i < lista.Count; i++) { if (i > 0) sb.Append(", "); Json(sb, lista[i], nivel + 1); } sb.Append("]"); return; }
        sb.Append("[\n");
        for (int i = 0; i < lista.Count; i++) { sb.Append(ind + "  "); Json(sb, lista[i], nivel + 1); sb.Append(i < lista.Count - 1 ? ",\n" : "\n"); }
        sb.Append(ind + "]"); return;
    }
    sb.Append(Esc(o.ToString()));
}
void Gravar(string caminho, object o) {
    var sb = new System.Text.StringBuilder(); Json(sb, o, 0);
    System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(caminho));
    System.IO.File.WriteAllText(caminho, sb.ToString(), new System.Text.UTF8Encoding(false));
}
Dictionary<string, object> D(params object[] kv) {
    var d = new Dictionary<string, object>();
    for (int i = 0; i + 1 < kv.Length; i += 2) if (kv[i + 1] != null) d[(string)kv[i]] = kv[i + 1];
    return d;
}
long IdV(ElementId id) => id == null ? -1 : id.Value;
string NomeEl(ElementId id) { if (id == null || id == ElementId.InvalidElementId) return null; var e = document.GetElement(id); return e == null ? null : e.Name; }
List<object> Pm(XYZ p) => p == null ? null : new List<object> { p.X * FT, p.Y * FT, p.Z * FT };
string Cor(Color c) { try { return c != null && c.IsValid ? c.Red + "," + c.Green + "," + c.Blue : null; } catch { return null; } }
string ValorParam(Parameter p) {
    try {
        if (p == null || !p.HasValue) return null;
        switch (p.StorageType) {
            case StorageType.String: return p.AsString();
            case StorageType.ElementId: { var id = p.AsElementId(); if (id == ElementId.InvalidElementId) return null; var e = document.GetElement(id); return e != null ? e.Name : p.AsValueString(); }
            default: return p.AsValueString() ?? (p.StorageType == StorageType.Integer ? p.AsInteger().ToString(ci) : p.AsDouble().ToString(ci));
        }
    } catch { return null; }
}
Dictionary<string, object> Parametros(Element e) {
    var d = new Dictionary<string, object>();
    if (e == null) return d;
    try {
        foreach (Parameter p in e.Parameters) {
            var v = ValorParam(p); if (string.IsNullOrEmpty(v)) continue;
            var n = p.Definition?.Name ?? "?"; if (d.ContainsKey(n)) n = n + " [" + p.Id.Value + "]";
            d[n] = v;
        }
    } catch { }
    return new Dictionary<string, object>(d.OrderBy(x => x.Key).ToDictionary(x => x.Key, x => x.Value));
}
string LP(Element e, BuiltInParameter bip) { try { return ValorParam(e.get_Parameter(bip)); } catch { return null; } }

// ---------- tipos (gravados uma vez, em tipos.json)
var tipos = new Dictionary<string, object>();
string RegistrarTipo(ElementId tid) {
    if (tid == null || tid == ElementId.InvalidElementId) return null;
    var chave = tid.Value.ToString(ci);
    if (!tipos.ContainsKey(chave)) {
        var t = document.GetElement(tid) as ElementType;
        if (t == null) return null;
        var reg = D("id", tid.Value, "nome", t.Name, "familia", t.FamilyName, "categoria", t.Category?.Name, "classe", t.GetType().Name, "parametros", Parametros(t));
        try {
            if (t is FilledRegionType fr) {
                reg["preenchimento"] = D("frente_padrao", NomeEl(fr.ForegroundPatternId), "frente_cor", Cor(fr.ForegroundPatternColor),
                    "fundo_padrao", NomeEl(fr.BackgroundPatternId), "fundo_cor", Cor(fr.BackgroundPatternColor), "mascara", fr.IsMasking, "espessura_linha", fr.LineWeight);
            }
        } catch { }
        tipos[chave] = reg;
    }
    return chave;
}

// ---------- coordenadas de papel de uma vista
Func<View, Func<XYZ, List<object>>> FabricaPapel = v => {
    try {
        if (v is ViewSheet) return p => p == null ? null : new List<object> { p.X * 304.8, p.Y * 304.8 };
        double esc = v.Scale > 0 ? v.Scale : 1;
        XYZ orig = v.Origin; XYZ dx = v.RightDirection, dy = v.UpDirection;
        try { var cb = v.CropBox; if (cb != null && cb.Enabled | v.CropBoxActive) orig = cb.Transform.OfPoint(cb.Min); else if (cb != null) orig = cb.Transform.OfPoint(cb.Min); } catch { }
        return p => p == null ? null : new List<object> { (p - orig).DotProduct(dx) * 304.8 / esc, (p - orig).DotProduct(dy) * 304.8 / esc };
    } catch { return p => null; }
};

// ---------- sobreposições gráficas
Dictionary<string, object> Sobreposicao(OverrideGraphicSettings o) {
    if (o == null) return null;
    var d = D("linha_cor", Cor(o.ProjectionLineColor), "linha_espessura", o.ProjectionLineWeight > 0 ? (object)o.ProjectionLineWeight : null,
              "linha_padrao", NomeEl(o.ProjectionLinePatternId), "corte_linha_cor", Cor(o.CutLineColor),
              "corte_linha_espessura", o.CutLineWeight > 0 ? (object)o.CutLineWeight : null,
              "superficie_padrao", NomeEl(o.SurfaceForegroundPatternId), "superficie_cor", Cor(o.SurfaceForegroundPatternColor),
              "superficie_fundo_padrao", NomeEl(o.SurfaceBackgroundPatternId), "corte_padrao", NomeEl(o.CutForegroundPatternId),
              "corte_cor", Cor(o.CutForegroundPatternColor), "meio_tom", o.Halftone ? (object)true : null,
              "transparencia", o.Transparency > 0 ? (object)o.Transparency : null, "detalhe", o.DetailLevel != ViewDetailLevel.Undefined ? o.DetailLevel.ToString() : null);
    return d.Count == 0 ? null : d;
}

// ---------- referência (para cotas)
Dictionary<string, object> Ref(Reference r) {
    if (r == null) return null;
    var d = D("elemento_id", IdV(r.ElementId), "tipo_referencia", r.ElementReferenceType.ToString());
    try { var e = document.GetElement(r.ElementId); if (e != null) { d["elemento"] = e.Name; d["categoria"] = e.Category?.Name; } } catch { }
    try { if (r.LinkedElementId != ElementId.InvalidElementId) d["vinculado_id"] = IdV(r.LinkedElementId); } catch { }
    try { d["estavel"] = r.ConvertToStableRepresentation(document); } catch { }
    return d;
}

// ---------- ficha de um elemento numa vista
Dictionary<string, object> Ficha(Element e, View v, Func<XYZ, List<object>> papel, bool anotacao) {
    var cat = e.Category;
    var d = D("id", IdV(e.Id), "categoria", cat?.Name, "tipo_categoria", cat?.CategoryType.ToString(), "classe", e.GetType().Name,
              "nome", e.Name, "tipo_id", RegistrarTipo(e.GetTypeId()), "da_vista", e.OwnerViewId == v.Id ? (object)true : null);
    try { var tp = document.GetElement(e.GetTypeId()) as ElementType; if (tp != null) { d["familia"] = tp.FamilyName; d["tipo"] = tp.Name; } } catch { }
    try { var gid = e.GroupId; if (gid != ElementId.InvalidElementId) d["grupo"] = NomeEl(gid); } catch { }
    try { var bb = e.get_BoundingBox(v); if (bb != null) { var a = bb.Transform.OfPoint(bb.Min); var b = bb.Transform.OfPoint(bb.Max); d["caixa_m"] = D("min", Pm(a), "max", Pm(b)); d["caixa_mm"] = D("min", papel(a), "max", papel(b)); } } catch { }
    try {
        if (e.Location is LocationPoint lp) { d["ponto_m"] = Pm(lp.Point); d["ponto_mm"] = papel(lp.Point); try { d["rotacao_graus"] = lp.Rotation * 180 / Math.PI; } catch { } }
        else if (e.Location is LocationCurve lc) { var c = lc.Curve; d["linha_m"] = D("inicio", Pm(c.GetEndPoint(0)), "fim", Pm(c.GetEndPoint(1)), "comprimento", c.Length * FT); d["linha_mm"] = D("inicio", papel(c.GetEndPoint(0)), "fim", papel(c.GetEndPoint(1))); }
    } catch { }
    try { var o = Sobreposicao(v.GetElementOverrides(e.Id)); if (o != null) d["sobreposicao_elemento"] = o; } catch { }
    try { if (e.IsHidden(v)) d["oculto_na_vista"] = true; } catch { }
    var coment = LP(e, BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS); if (!string.IsNullOrEmpty(coment)) d["comentarios"] = coment;
    var marca = LP(e, BuiltInParameter.ALL_MODEL_MARK); if (!string.IsNullOrEmpty(marca)) d["marca"] = marca;

    try {
        switch (e) {
            case TextNote tn: {
                var tt = document.GetElement(tn.GetTypeId());
                d["texto"] = tn.Text; d["ponto_mm"] = papel(tn.Coord); d["ponto_m"] = Pm(tn.Coord);
                d["alinhamento"] = tn.HorizontalAlignment.ToString() + "/" + tn.VerticalAlignment.ToString();
                d["largura_caixa_mm"] = tn.Width * 304.8; d["linhas_chamada"] = tn.GetLeaders().Count;
                try { var lds = new List<object>(); foreach (Leader ld in tn.GetLeaders()) lds.Add(D("fim_mm", papel(ld.End), "cotovelo_mm", papel(ld.Elbow), "ancora_mm", papel(ld.Anchor))); if (lds.Count > 0) d["chamadas_mm"] = lds; } catch { }
                try { d["rotacao_graus"] = Math.Atan2(tn.BaseDirection.DotProduct(v.UpDirection), tn.BaseDirection.DotProduct(v.RightDirection)) * 180 / Math.PI; } catch { }
                if (tt != null) d["estilo_texto"] = D("fonte", LP(tt, BuiltInParameter.TEXT_FONT), "altura", LP(tt, BuiltInParameter.TEXT_SIZE),
                    "largura", LP(tt, BuiltInParameter.TEXT_WIDTH_SCALE), "negrito", LP(tt, BuiltInParameter.TEXT_STYLE_BOLD), "cor_int", LP(tt, BuiltInParameter.LINE_COLOR),
                    "fundo", LP(tt, BuiltInParameter.TEXT_BACKGROUND), "caixa", LP(tt, BuiltInParameter.TEXT_BOX_VISIBILITY));
                break;
            }
            case Dimension dm: {
                d["tipo_cota"] = dm.DimensionType?.Name; d["forma"] = dm.DimensionShape.ToString();
                if (dm.NumberOfSegments == 0) {
                    d["valor"] = dm.ValueString; try { if (dm.Value.HasValue) d["valor_m"] = dm.Value.Value * FT; } catch { }
                    d["prefixo"] = dm.Prefix; d["sufixo"] = dm.Suffix; d["substituicao"] = string.IsNullOrEmpty(dm.ValueOverride) ? null : dm.ValueOverride;
                    d["acima"] = string.IsNullOrEmpty(dm.Above) ? null : dm.Above; d["abaixo"] = string.IsNullOrEmpty(dm.Below) ? null : dm.Below;
                    try { d["texto_mm"] = papel(dm.TextPosition); } catch { }
                    try { d["origem_mm"] = papel(dm.Origin); } catch { }
                } else {
                    var segs = new List<object>();
                    foreach (DimensionSegment sg in dm.Segments) {
                        var s = D("valor", sg.ValueString, "prefixo", sg.Prefix, "sufixo", sg.Suffix, "substituicao", string.IsNullOrEmpty(sg.ValueOverride) ? null : sg.ValueOverride);
                        try { if (sg.Value.HasValue) s["valor_m"] = sg.Value.Value * FT; } catch { }
                        try { s["texto_mm"] = papel(sg.TextPosition); } catch { }
                        try { s["origem_mm"] = papel(sg.Origin); } catch { }
                        segs.Add(s);
                    }
                    d["segmentos"] = segs;
                }
                try { var ln = dm.Curve as Line; if (ln != null) { d["direcao"] = new List<object> { ln.Direction.DotProduct(v.RightDirection), ln.Direction.DotProduct(v.UpDirection) }; d["linha_cota_mm"] = papel(ln.Origin); } } catch { }
                var refs = new List<object>(); try { foreach (Reference r in dm.References) refs.Add(Ref(r)); } catch { }
                d["referencias"] = refs;
                if (dm is SpotDimension sd) {
                    try { d["ponto_mm"] = papel(sd.Origin); d["chamada"] = sd.HasLeader; } catch { }
                    if (sd.HasLeader) { try { var l = D(); try { l["fim_mm"] = papel(sd.LeaderEndPosition); } catch { l["fim"] = "no ponto de origem (sem posição própria na API)"; l["fim_mm"] = papel(sd.Origin); } try { l["ombro_mm"] = papel(sd.LeaderShoulderPosition); } catch { } if (l.Count > 0) d["chamadas_mm"] = new List<object> { l }; } catch { } }
                    /* elevação/coordenada/inclinação de ponto: ValueString vem vazio; o valor exibido está nos parâmetros da instância */
                    if (!d.ContainsKey("valor") || d["valor"] == null) {
                        var sup = LP(sd, BuiltInParameter.SPOT_ELEV_SINGLE_OR_UPPER_VALUE); var inf = LP(sd, BuiltInParameter.SPOT_ELEV_LOWER_VALUE);
                        if (!string.IsNullOrEmpty(sup)) { d["valor"] = sup; d["valor_origem"] = "SPOT_ELEV_SINGLE_OR_UPPER_VALUE"; }
                        if (!string.IsNullOrEmpty(inf)) d["valor_inferior"] = inf;
                        if (!d.ContainsKey("valor") || d["valor"] == null) {
                            try { foreach (Parameter p in sd.Parameters) { var nm = p.Definition?.Name ?? ""; if (nm.StartsWith("Valor") || nm.Contains("Inclina") || nm.Contains("Coordenada")) { var vv = ValorParam(p); if (!string.IsNullOrEmpty(vv)) { d["valor"] = vv; d["valor_origem"] = nm; break; } } } } catch { }
                        }
                        var exib = LP(sd, BuiltInParameter.SPOT_ELEV_DISPLAY_ELEVATIONS); if (exib != null) d["exibir"] = exib;
                    }
                }
                break;
            }
            case IndependentTag it: {
                d["texto"] = it.TagText; d["chamada"] = it.HasLeader; d["orientacao"] = it.TagOrientation.ToString();
                if (it.HasLeader) {
                    try { d["chamada_condicao"] = it.LeaderEndCondition.ToString(); } catch { }
                    try { var lds = new List<object>(); foreach (var rf in it.GetTaggedReferences()) { var l = D(); try { l["fim_mm"] = papel(it.GetLeaderEnd(rf)); } catch { l["fim"] = it.LeaderEndCondition == LeaderEndCondition.Attached ? "anexado ao elemento" : "não lido"; } try { if (it.HasLeaderElbow(rf)) l["cotovelo_mm"] = papel(it.GetLeaderElbow(rf)); } catch { } if (l.Count > 0) lds.Add(l); } if (lds.Count > 0) d["chamadas_mm"] = lds; } catch { }
                }
                try { d["cabeca_mm"] = papel(it.TagHeadPosition); d["cabeca_m"] = Pm(it.TagHeadPosition); } catch { }
                try { d["identificador_de_material"] = it.IsMaterialTag ? (object)true : null; } catch { }
                if (string.IsNullOrEmpty(it.TagText)) { try { var mats = new List<object>(); string tipoRef = null; foreach (var rf in it.GetTaggedReferences()) { tipoRef = rf.ElementReferenceType.ToString(); var el = document.GetElement(rf.ElementId); if (el != null) foreach (var mid in el.GetMaterialIds(false)) { var mt = document.GetElement(mid) as Material; if (mt != null) mats.Add(D("material", mt.Name, "descricao", mt.get_Parameter(BuiltInParameter.ALL_MODEL_DESCRIPTION)?.AsString())); } } d["texto_situacao"] = it.IsMaterialTag && tipoRef == "REFERENCE_TYPE_NONE" ? "vazio na API: identificador de material aponta o elemento inteiro (sem face), o Revit não resolve o material" : "vazio na API (referência " + (tipoRef ?? "?") + ")"; if (mats.Count > 0) d["materiais_do_elemento"] = mats; } catch (Exception ex) { d["texto_situacao"] = "vazio na API (" + ex.Message + ")"; } }
                var alvos = new List<object>();
                try { foreach (var lid in it.GetTaggedElementIds()) { var te = document.GetElement(lid.HostElementId); alvos.Add(D("id", IdV(lid.HostElementId), "vinculado_id", lid.LinkedElementId != ElementId.InvalidElementId ? (object)IdV(lid.LinkedElementId) : null, "categoria", te?.Category?.Name, "nome", te?.Name, "tipo", te == null ? null : NomeEl(te.GetTypeId()))); } } catch { }
                d["referencia"] = alvos;
                break;
            }
            case SpatialElementTag st: {
                d["chamada"] = st.HasLeader;
                if (st.HasLeader) { try { var l = D(); try { l["fim_mm"] = papel(st.LeaderEnd); } catch { } try { if (st.HasElbow) l["cotovelo_mm"] = papel(st.LeaderElbow); } catch { } if (l.Count > 0) d["chamadas_mm"] = new List<object> { l }; } catch { } }
                try { d["cabeca_mm"] = papel(st.TagHeadPosition); d["cabeca_m"] = Pm(st.TagHeadPosition); } catch { }
                try { if (st is Autodesk.Revit.DB.Architecture.RoomTag rt && rt.Room != null) d["referencia"] = D("id", IdV(rt.Room.Id), "categoria", "Ambientes", "nome", rt.Room.Name, "numero", rt.Room.Number, "area_m2", rt.Room.Area * FT * FT, "nivel", rt.Room.Level?.Name); } catch { }
                try { if (st is Autodesk.Revit.DB.Architecture.RoomTag rt2) d["texto"] = rt2.TagText; } catch { }
                break;
            }
            case FilledRegion fr: {
                var loops = new List<object>(); double area = 0;
                try {
                    foreach (var cl in fr.GetBoundaries()) {
                        var pts = new List<object>(); foreach (Curve c in cl) pts.Add(papel(c.GetEndPoint(0)));
                        loops.Add(D("pontos_mm", pts, "perimetro_m", cl.GetExactLength() * FT));
                    }
                    try { var sol = GeometryCreationUtilities.CreateExtrusionGeometry(fr.GetBoundaries(), v.ViewDirection, 1.0); area = sol.Volume * FT * FT; d["area_m2"] = area; } catch { }
                } catch { }
                d["contornos"] = loops; d["mascara"] = fr.IsMasking;
                break;
            }
            case CurveElement ce: {
                d["estilo_linha"] = ce.LineStyle?.Name;
                try { var gs = ce.LineStyle as GraphicsStyle; var sc = gs?.GraphicsStyleCategory; if (sc != null) { d["estilo_cor"] = Cor(sc.LineColor); d["estilo_espessura"] = sc.GetLineWeight(GraphicsStyleType.Projection); d["estilo_padrao"] = NomeEl(sc.GetLinePatternId(GraphicsStyleType.Projection)); } } catch { }
                try { var c = ce.GeometryCurve; d["linha_mm"] = D("inicio", papel(c.GetEndPoint(0)), "fim", papel(c.GetEndPoint(1))); d["linha_m"] = D("inicio", Pm(c.GetEndPoint(0)), "fim", Pm(c.GetEndPoint(1)), "comprimento", c.Length * FT, "curva", c.GetType().Name); } catch { }
                break;
            }
            case FamilyInstance fi: {
                try { if (fi.Host != null) d["hospedeiro"] = D("id", IdV(fi.Host.Id), "categoria", fi.Host.Category?.Name, "nome", fi.Host.Name); } catch { }
                try { var room = fi.Room; if (room != null) d["ambiente"] = room.Name; } catch { }
                try { d["espelhada"] = fi.Mirrored ? (object)true : null; d["frente"] = new List<object> { fi.FacingOrientation.DotProduct(v.RightDirection), fi.FacingOrientation.DotProduct(v.UpDirection) }; } catch { }
                try { if (fi.SuperComponent != null) d["subcomponente_de"] = IdV(fi.SuperComponent.Id); } catch { }
                break;
            }
            case Autodesk.Revit.DB.Architecture.Room rm: {
                d["texto"] = rm.Name; d["numero"] = rm.Number; d["area_m2"] = rm.Area * FT * FT; d["nivel"] = rm.Level?.Name;
                break;
            }
            case Level lv: { d["elevacao_m"] = lv.Elevation * FT; break; }
            case Grid gr: { d["texto"] = gr.Name; break; }
            case Viewport vp: {
                var vv = document.GetElement(vp.ViewId) as View;
                d["referencia"] = D("id", IdV(vp.ViewId), "vista", vv?.Name, "tipo_vista", vv?.ViewType.ToString(), "escala", vv?.Scale);
                try { var ol = vp.GetBoxOutline(); d["caixa_mm"] = D("min", papel(ol.MinimumPoint), "max", papel(ol.MaximumPoint)); d["centro_mm"] = papel(vp.GetBoxCenter()); } catch { }
                try { d["titulo_deslocamento_mm"] = papel(vp.LabelOffset); d["titulo_linha_mm"] = vp.LabelLineLength * 304.8; } catch { }
                try { d["rotacao"] = vp.Rotation.ToString(); } catch { }
                break;
            }
            case ScheduleSheetInstance ssi: {
                d["referencia"] = D("id", IdV(ssi.ScheduleId), "tabela", NomeEl(ssi.ScheduleId));
                try { d["ponto_mm"] = papel(ssi.Point); } catch { }
                break;
            }
        }
    } catch (Exception ex) { d["erro_leitura"] = ex.Message; }

    // vista gerada por uma marca (corte, elevação, chamada) que aparece nesta vista
    try {
        if (cat != null && (cat.Id.Value == (long)BuiltInCategory.OST_Viewers || cat.Id.Value == (long)BuiltInCategory.OST_Sections || cat.Id.Value == (long)BuiltInCategory.OST_Elev || cat.Id.Value == (long)BuiltInCategory.OST_Callouts)) {
            var gerada = new FilteredElementCollector(document).OfClass(typeof(View)).Cast<View>().FirstOrDefault(x => !x.IsTemplate && x.Name == e.Name);
            if (gerada != null) d["referencia_vista"] = D("id", IdV(gerada.Id), "vista", gerada.Name, "tipo_vista", gerada.ViewType.ToString());
        }
    } catch { }
    if (anotacao || todosParametros) d["parametros"] = Parametros(e);
    return d;
}

// ---------- organização do navegador (pasta de cada vista)
BrowserOrganization orgVistas = null, orgFolhas = null;
try { orgVistas = BrowserOrganization.GetCurrentBrowserOrganizationForViews(document); } catch { }
try { orgFolhas = BrowserOrganization.GetCurrentBrowserOrganizationForSheets(document); } catch { }
List<object> Pastas(BrowserOrganization org, ElementId id) {
    var l = new List<object>();
    try { if (org != null) foreach (var fi in org.GetFolderItems(id)) l.Add(D("pasta", fi.Name, "parametro", fi.ElementId != ElementId.InvalidElementId ? (NomeEl(fi.ElementId) ?? (fi.ElementId.Value < 0 ? ((BuiltInParameter)(int)fi.ElementId.Value).ToString() : fi.ElementId.Value.ToString(ci))) : null)); } catch { }
    return l;
}

// mapa vista -> folha
var folhaDaVista = new Dictionary<long, string>();
foreach (var sh in new FilteredElementCollector(document).OfClass(typeof(ViewSheet)).Cast<ViewSheet>()) {
    try { foreach (var vid in sh.GetAllPlacedViews()) folhaDaVista[vid.Value] = sh.SheetNumber + " - " + sh.Name; } catch { }
    try { foreach (var ssi in new FilteredElementCollector(document, sh.Id).OfClass(typeof(ScheduleSheetInstance)).Cast<ScheduleSheetInstance>()) folhaDaVista[ssi.ScheduleId.Value] = sh.SheetNumber + " - " + sh.Name; } catch { }
}
var todasVistas = new FilteredElementCollector(document).OfClass(typeof(View)).Cast<View>().ToList();
var usoTemplate = todasVistas.Where(x => !x.IsTemplate && x.ViewTemplateId != ElementId.InvalidElementId).GroupBy(x => x.ViewTemplateId.Value).ToDictionary(g => g.Key, g => g.Select(x => (object)x.Name).ToList());

var resumo = new List<string>();
resumo.Add("Projeto: " + document.Title + " | " + document.PathName);
resumo.Add("Lido em: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " | Revit " + document.Application.VersionNumber);
resumo.Add("Pasta: " + pasta);

// =============== NAVEGADOR
if (oQue.Contains("navegador")) {
    var nav = new Dictionary<string, object>();
    nav["projeto"] = D("titulo", document.Title, "caminho", document.PathName, "informacoes", Parametros(document.ProjectInformation));
    Dictionary<string, object> Org(BrowserOrganization o) {
        if (o == null) return null;
        var r = D("nome", o.Name, "parametros", Parametros(o));
        try { r["ordenar_por"] = NomeEl(o.SortingParameterId) ?? (o.SortingParameterId.Value < 0 ? ((BuiltInParameter)(int)o.SortingParameterId.Value).ToString() : null); r["ordem"] = o.SortingOrder.ToString(); } catch { }
        return r;
    }
    nav["organizacao_vistas_ativa"] = Org(orgVistas);
    nav["organizacao_folhas_ativa"] = Org(orgFolhas);
    nav["organizacoes_existentes"] = new FilteredElementCollector(document).OfClass(typeof(BrowserOrganization)).Cast<BrowserOrganization>().Select(o => (object)D("nome", o.Name, "tipo", o.Type.ToString())).ToList();

    var listaVistas = new List<object>();
    foreach (var v in todasVistas.Where(x => !x.IsTemplate && !(x is ViewSheet)).OrderBy(x => x.ViewType.ToString()).ThenBy(x => x.Name)) {
        if (v.ViewType == ViewType.ProjectBrowser || v.ViewType == ViewType.SystemBrowser || v.ViewType == ViewType.Internal || v.ViewType == ViewType.Undefined) continue;
        string folha; folhaDaVista.TryGetValue(v.Id.Value, out folha);
        listaVistas.Add(D("id", IdV(v.Id), "nome", v.Name, "tipo", v.ViewType.ToString(), "escala", v.Scale, "modelo", NomeEl(v.ViewTemplateId),
                          "nivel", v.GenLevel?.Name, "folha", folha, "pastas", Pastas(orgVistas, v.Id), "dependente_de", v.GetPrimaryViewId() != ElementId.InvalidElementId ? NomeEl(v.GetPrimaryViewId()) : null));
    }
    nav["vistas"] = listaVistas;
    nav["vistas_fora_de_folha"] = listaVistas.Cast<Dictionary<string, object>>().Where(x => !x.ContainsKey("folha") && (string)x["tipo"] != "Schedule").Select(x => x["nome"]).ToList();

    var listaFolhas = new List<object>();
    foreach (var sh in new FilteredElementCollector(document).OfClass(typeof(ViewSheet)).Cast<ViewSheet>().OrderBy(x => x.SheetNumber))
        listaFolhas.Add(D("id", IdV(sh.Id), "numero", sh.SheetNumber, "nome", sh.Name, "pastas", Pastas(orgFolhas, sh.Id), "vistas", sh.GetAllPlacedViews().Select(x => (object)NomeEl(x)).ToList(), "placeholder", sh.IsPlaceholder ? (object)true : null));
    nav["folhas"] = listaFolhas;

    var modelos = new List<object>();
    foreach (var t in todasVistas.Where(x => x.IsTemplate).OrderBy(x => x.Name)) {
        var controla = new List<object>();
        try { var nao = new HashSet<long>(t.GetNonControlledTemplateParameterIds().Select(x => x.Value)); foreach (var pid in t.GetTemplateParameterIds()) if (!nao.Contains(pid.Value)) controla.Add(pid.Value < 0 ? ((BuiltInParameter)(int)pid.Value).ToString() : (NomeEl(pid) ?? pid.Value.ToString(ci))); } catch { }
        List<object> usa; usoTemplate.TryGetValue(t.Id.Value, out usa);
        var filtrosT = new List<object>(); try { foreach (var fid in t.GetFilters()) filtrosT.Add(NomeEl(fid)); } catch { }
        modelos.Add(D("nome", t.Name, "tipo", t.ViewType.ToString(), "escala", t.Scale, "detalhe", t.DetailLevel.ToString(), "controla", controla, "filtros", filtrosT, "usado_em", usa ?? new List<object>()));
    }
    nav["modelos_de_vista"] = modelos;

    var filtros = new List<object>();
    foreach (var f in new FilteredElementCollector(document).OfClass(typeof(FilterElement)).Cast<FilterElement>().OrderBy(x => x.Name)) {
        var r = D("nome", f.Name, "classe", f.GetType().Name);
        try { if (f is ParameterFilterElement pf) r["categorias"] = pf.GetCategories().Select(x => (object)(Category.GetCategory(document, x)?.Name ?? x.Value.ToString(ci))).ToList(); } catch { }
        r["usado_em"] = todasVistas.Where(x => { try { return x.GetFilters().Contains(f.Id); } catch { return false; } }).Select(x => (object)((x.IsTemplate ? "[modelo] " : "") + x.Name)).ToList();
        filtros.Add(r);
    }
    nav["filtros"] = filtros;

    var familias = new List<object>();
    var contagem = new FilteredElementCollector(document).OfClass(typeof(FamilyInstance)).Cast<FamilyInstance>().GroupBy(x => x.Symbol.Family.Id.Value).ToDictionary(g => g.Key, g => g.Count());
    foreach (var fam in new FilteredElementCollector(document).OfClass(typeof(Family)).Cast<Family>().OrderBy(x => x.Name)) {
        int n; contagem.TryGetValue(fam.Id.Value, out n);
        familias.Add(D("nome", fam.Name, "categoria", fam.FamilyCategory?.Name, "tipos", fam.GetFamilySymbolIds().Select(x => (object)NomeEl(x)).ToList(), "instancias", n, "escritorio", fam.Name.StartsWith("VZ") ? (object)true : null));
    }
    nav["familias"] = familias;
    nav["vinculos"] = new FilteredElementCollector(document).OfClass(typeof(RevitLinkType)).Select(x => (object)D("tipo", "RVT", "nome", x.Name))
        .Concat(new FilteredElementCollector(document).OfClass(typeof(CADLinkType)).Select(x => (object)D("tipo", "CAD", "nome", x.Name)))
        .Concat(new FilteredElementCollector(document).OfClass(typeof(ImageType)).Select(x => (object)D("tipo", "Imagem", "nome", x.Name))).ToList();
    nav["estilos_de_linha"] = new FilteredElementCollector(document).OfClass(typeof(GraphicsStyle)).Cast<GraphicsStyle>()
        .Where(g => g.GraphicsStyleCategory?.Parent?.Id.Value == (long)BuiltInCategory.OST_Lines && g.GraphicsStyleType == GraphicsStyleType.Projection)
        .Select(g => { var c = g.GraphicsStyleCategory; return (object)D("nome", c.Name, "cor", Cor(c.LineColor), "espessura", c.GetLineWeight(GraphicsStyleType.Projection), "padrao", NomeEl(c.GetLinePatternId(GraphicsStyleType.Projection))); }).ToList();
    nav["tipos_de_texto"] = new FilteredElementCollector(document).OfClass(typeof(TextNoteType)).Select(t => (object)D("nome", t.Name, "fonte", LP(t, BuiltInParameter.TEXT_FONT), "altura", LP(t, BuiltInParameter.TEXT_SIZE), "largura", LP(t, BuiltInParameter.TEXT_WIDTH_SCALE), "negrito", LP(t, BuiltInParameter.TEXT_STYLE_BOLD), "cor_int", LP(t, BuiltInParameter.LINE_COLOR))).ToList();
    nav["tipos_de_cota"] = new FilteredElementCollector(document).OfClass(typeof(DimensionType)).Cast<DimensionType>().Where(t => t.Name != "").Select(t => (object)D("nome", t.Name, "estilo", t.StyleType.ToString(), "parametros", Parametros(t))).ToList();
    Gravar(System.IO.Path.Combine(pasta, "navegador.json"), nav);
    resumo.Add("NAVEGADOR: " + listaVistas.Count + " vistas, " + listaFolhas.Count + " folhas, " + modelos.Count + " modelos de vista, " + filtros.Count + " filtros, " + familias.Count + " famílias.");
}

// ---------- ficha da vista (cabeçalho)
Dictionary<string, object> FichaVista(View v) {
    string folha; folhaDaVista.TryGetValue(v.Id.Value, out folha);
    var d = D("id", IdV(v.Id), "nome", v.Name, "tipo", v.ViewType.ToString(), "escala", v.Scale, "detalhe", v.DetailLevel.ToString(),
              "estilo_visual", v.DisplayStyle.ToString(), "disciplina", LP(v, BuiltInParameter.VIEW_DISCIPLINE), "modelo", NomeEl(v.ViewTemplateId),
              "nivel", v.GenLevel?.Name, "fase", LP(v, BuiltInParameter.VIEW_PHASE), "filtro_fase", LP(v, BuiltInParameter.VIEW_PHASE_FILTER),
              "folha", folha, "pastas_navegador", Pastas(v is ViewSheet ? orgFolhas : orgVistas, v.Id),
              "direcoes", D("direita", Pm(v.RightDirection), "cima", Pm(v.UpDirection), "olhar", Pm(v.ViewDirection)));
    try {
        var cb = v.CropBox;
        if (cb != null && !(v is ViewSheet)) {
            d["recorte"] = D("ligado", v.CropBoxActive, "visivel", v.CropBoxVisible, "largura_m", (cb.Max.X - cb.Min.X) * FT, "altura_m", (cb.Max.Y - cb.Min.Y) * FT,
                             "largura_mm", (cb.Max.X - cb.Min.X) * 304.8 / Math.Max(1, v.Scale), "altura_mm", (cb.Max.Y - cb.Min.Y) * 304.8 / Math.Max(1, v.Scale),
                             "anotacao_ligado", LP(v, BuiltInParameter.VIEWER_ANNOTATION_CROP_ACTIVE), "forma_nao_retangular", v.GetCropRegionShapeManager()?.ShapeSet == true ? (object)true : null);
        }
    } catch { }
    try {
        if (v is ViewPlan vpn) {
            var vr = vpn.GetViewRange();
            Func<PlanViewPlane, object> Pl = pl => D("nivel", NomeEl(vr.GetLevelId(pl)), "deslocamento_m", vr.GetOffset(pl) * FT);
            d["faixa_vista"] = D("superior", Pl(PlanViewPlane.TopClipPlane), "corte", Pl(PlanViewPlane.CutPlane), "inferior", Pl(PlanViewPlane.BottomClipPlane), "profundidade", Pl(PlanViewPlane.ViewDepthPlane));
            try { d["subposicao"] = D("base", NomeEl(vpn.GetUnderlayBaseLevel()), "topo", NomeEl(vpn.GetUnderlayTopLevel()), "orientacao", vpn.GetUnderlayOrientation().ToString()); } catch { }
        }
    } catch { }
    // V/G: categorias ocultas e sobreposições por categoria
    var ocultas = new List<object>(); var sobrepostas = new List<object>();
    foreach (Category c in document.Settings.Categories) {
        try {
            if (v.CanCategoryBeHidden(c.Id) && v.GetCategoryHidden(c.Id)) { ocultas.Add(c.Name); continue; }
            var o = Sobreposicao(v.GetCategoryOverrides(c.Id)); if (o != null) { o["categoria"] = c.Name; sobrepostas.Add(o); }
            foreach (Category sc in c.SubCategories) {
                if (v.CanCategoryBeHidden(sc.Id) && v.GetCategoryHidden(sc.Id)) ocultas.Add(c.Name + " : " + sc.Name);
            }
        } catch { }
    }
    d["categorias_ocultas"] = ocultas; d["sobreposicoes_categoria"] = sobrepostas;
    var filtrosV = new List<object>();
    try { foreach (var fid in v.GetFilters()) { var r = D("filtro", NomeEl(fid), "visivel", v.GetFilterVisibility(fid)); try { r["ativo"] = v.GetIsFilterEnabled(fid); } catch { } var o = Sobreposicao(v.GetFilterOverrides(fid)); if (o != null) r["grafico"] = o; filtrosV.Add(r); } } catch { }
    d["filtros"] = filtrosV;
    d["parametros"] = Parametros(v);
    // tabela: campos e larguras
    try {
        if (v is ViewSchedule vs && !vs.IsTitleblockRevisionSchedule) {
            var def = vs.Definition; var campos = new List<object>();
            for (int i = 0; i < def.GetFieldCount(); i++) { var f = def.GetField(i); campos.Add(D("nome", f.GetName(), "cabecalho", f.ColumnHeading, "largura_mm", f.GridColumnWidth * 304.8, "oculto", f.IsHidden ? (object)true : null, "alinhamento", f.HorizontalAlignment.ToString())); }
            var ords = new List<object>(); for (int i = 0; i < def.GetSortGroupFieldCount(); i++) { var sg = def.GetSortGroupField(i); ords.Add(D("campo", def.GetField(sg.FieldId).GetName(), "ordem", sg.SortOrder.ToString(), "cabecalho", sg.ShowHeader, "rodape", sg.ShowFooter)); }
            d["tabela"] = D("categoria", Category.GetCategory(document, def.CategoryId)?.Name, "campos", campos, "ordenacao", ords, "filtros", def.GetFilterCount(), "itens_individuais", def.IsItemized, "totais", def.ShowGrandTotal);
            try { var td = vs.GetTableData().GetSectionData(SectionType.Body); d["tabela_linhas"] = td.NumberOfRows; } catch { }
        }
    } catch { }
    return d;
}

// ---------- varredura de uma vista (camadas 2 a 11 da regra)
List<Element> modeloTodo = null;
Dictionary<string, object> Varrer(View v) {
    var ficha = FichaVista(v);
    var papel = FabricaPapel(v);
    var itens = new List<object>(); var contagem = new Dictionary<string, object>();
    int total = 0, erros = 0;
    List<Element> visiveis;
    try { visiveis = new FilteredElementCollector(document, v.Id).WhereElementIsNotElementType().ToList(); } catch { visiveis = new List<Element>(); }
    var vistos = new HashSet<long>();
    foreach (var e in visiveis) {
        total++; vistos.Add(e.Id.Value);
        try {
            if (e is View || e.Category == null && !(e is Viewport)) { continue; }
            bool anot = e.Category != null && e.Category.CategoryType == CategoryType.Annotation || e.OwnerViewId == v.Id;
            itens.Add(Ficha(e, v, papel, anot));
            var cn = e.Category?.Name ?? e.GetType().Name; contagem[cn] = (contagem.ContainsKey(cn) ? (int)contagem[cn] : 0) + 1;
        } catch (Exception ex) { erros++; itens.Add(D("id", IdV(e.Id), "erro_leitura", ex.Message)); }
    }
    // camada 11: anotações da vista que estão ocultas (o coletor da vista não devolve)
    var ocultos = new List<object>(); var naoExibidos = new List<object>(); int internos = 0;
    try {
        foreach (var e in new FilteredElementCollector(document).OwnedByView(v.Id).WhereElementIsNotElementType()) {
            if (vistos.Contains(e.Id.Value)) continue;
            try {
                if (e.IsHidden(v)) { ocultos.Add(Ficha(e, v, papel, true)); continue; }
                /* elementos internos do Revit (croquis de regiões, planos de trabalho, caminho do sol): não são desenho da vista */
                var cnm = e.Category?.Name ?? "";
                if (e is Sketch || e is SketchPlane || e is SunAndShadowSettings || e.Category == null || cnm.StartsWith("<") || cnm == "Cotas de croqui automáticas" || cnm == "Caminho do sol" || cnm == "Eixo do plano de trabalho"
                    || (e is CurveElement ce0 && (ce0.LineStyle?.Name ?? "").StartsWith("<Croqui"))) { internos++; continue; }
                /* próprio da vista, não oculto, mas o coletor não devolve: registra com o motivo provável */
                var f = Ficha(e, v, papel, true);
                string motivo = "não exibido (motivo não identificado)";
                try { if (e.Category != null && v.CanCategoryBeHidden(e.Category.Id) && v.GetCategoryHidden(e.Category.Id)) motivo = "categoria oculta na vista (V/G)"; } catch { }
                try { if (motivo.StartsWith("não") && v.GetFilters().Any(fid => !v.GetFilterVisibility(fid))) motivo = "provável filtro de vista que oculta"; } catch { }
                try { var ws = e.WorksetId; if (motivo.StartsWith("não") && document.IsWorkshared && !v.IsWorksetVisible(ws)) motivo = "subprojeto oculto"; } catch { }
                try { var pc = e.get_Parameter(BuiltInParameter.PHASE_CREATED); if (pc != null) f["fase_criada"] = ValorParam(pc); var pd = e.get_Parameter(BuiltInParameter.PHASE_DEMOLISHED); if (pd != null && pd.HasValue) f["fase_demolida"] = ValorParam(pd); } catch { }
                try { var dop = e.DesignOption; if (dop != null) f["opcao_projeto"] = dop.Name; } catch { }
                f["motivo"] = motivo; naoExibidos.Add(f);
            } catch { }
        }
        if (procurarOcultos && !(v is ViewSheet) && !(v is ViewSchedule)) {
            if (modeloTodo == null) modeloTodo = new FilteredElementCollector(document).WhereElementIsNotElementType().Where(x => x.Category != null && x.Category.CategoryType == CategoryType.Model && x.ViewSpecific == false).ToList();
            foreach (var e in modeloTodo) { if (vistos.Contains(e.Id.Value)) continue; try { if (e.CanBeHidden(v) && e.IsHidden(v)) ocultos.Add(D("id", IdV(e.Id), "categoria", e.Category.Name, "nome", e.Name, "tipo", NomeEl(e.GetTypeId()))); } catch { } }
        }
    } catch { }
    ficha["contagem_por_categoria"] = new Dictionary<string, object>(contagem.OrderBy(x => x.Key).ToDictionary(x => x.Key, x => x.Value));
    ficha["conferencia"] = D("elementos_devolvidos_pela_api", total, "fichas", itens.Count, "ignorados_vistas_internas", total - itens.Count, "erros_leitura", erros, "ocultos_registrados", ocultos.Count, "nao_exibidos_registrados", naoExibidos.Count, "internos_ignorados", internos);
    ficha["itens"] = itens; ficha["ocultos"] = ocultos; ficha["nao_exibidos"] = naoExibidos;
    return ficha;
}

// =============== VISTAS
int nVistas = 0, nItens = 0;
if (oQue.Contains("vistas")) {
    foreach (var v in todasVistas.Where(x => !x.IsTemplate && !(x is ViewSheet)).OrderBy(x => x.Name)) {
        if (v.ViewType == ViewType.ProjectBrowser || v.ViewType == ViewType.SystemBrowser || v.ViewType == ViewType.Internal || v.ViewType == ViewType.Undefined) continue;
        if (v is ViewSchedule vs0 && (vs0.IsTitleblockRevisionSchedule || vs0.IsInternalKeynoteSchedule)) continue;
        if (!PassaFiltro(v.Name)) continue;
        try {
            var f = Varrer(v);
            Gravar(System.IO.Path.Combine(pasta, "vistas", Arquivo(v.Id.Value + " " + v.Name) + ".json"), f);
            nVistas++; nItens += ((List<object>)f["itens"]).Count;
        } catch (Exception ex) { resumo.Add("ERRO na vista " + v.Name + ": " + ex.Message); }
    }
    resumo.Add("VISTAS: " + nVistas + " lidas, " + nItens + " itens.");
}

// =============== FOLHAS
int nFolhas = 0;
if (oQue.Contains("folhas")) {
    foreach (var sh in new FilteredElementCollector(document).OfClass(typeof(ViewSheet)).Cast<ViewSheet>().OrderBy(x => x.SheetNumber)) {
        if (!PassaFiltro(sh.SheetNumber, sh.Name)) continue;
        try {
            var f = Varrer(sh);
            // carimbo: origem e medidas; posições dos itens também a partir da origem do carimbo
            var carimbos = new FilteredElementCollector(document, sh.Id).OfCategory(BuiltInCategory.OST_TitleBlocks).WhereElementIsNotElementType().Cast<FamilyInstance>().ToList();
            var listaC = new List<object>(); XYZ origemC = null;
            foreach (var tb in carimbos) {
                var o = tb.GetTransform().Origin; if (origemC == null) origemC = o;
                var bb = tb.get_BoundingBox(sh);
                listaC.Add(D("id", IdV(tb.Id), "familia", tb.Symbol.FamilyName, "tipo", tb.Symbol.Name, "origem_mm", new List<object> { o.X * 304.8, o.Y * 304.8 },
                             "caixa_mm", bb == null ? null : D("min", new List<object> { bb.Min.X * 304.8, bb.Min.Y * 304.8 }, "max", new List<object> { bb.Max.X * 304.8, bb.Max.Y * 304.8 }),
                             "parametros", Parametros(tb), "parametros_tipo", Parametros(tb.Symbol)));
            }
            f["carimbos"] = listaC;
            if (origemC != null) {
                foreach (Dictionary<string, object> it in (List<object>)f["itens"]) {
                    Func<object, object> Rel = pt => { var l = pt as List<object>; return l == null || l.Count < 2 ? null : new List<object> { (double)l[0] - origemC.X * 304.8, (double)l[1] - origemC.Y * 304.8 }; };
                    var rel = new Dictionary<string, object>();
                    if (it.ContainsKey("caixa_mm")) { var cx = (Dictionary<string, object>)it["caixa_mm"]; rel["min"] = Rel(cx.ContainsKey("min") ? cx["min"] : null); rel["max"] = Rel(cx.ContainsKey("max") ? cx["max"] : null); }
                    if (it.ContainsKey("ponto_mm")) rel["ponto"] = Rel(it["ponto_mm"]);
                    if (it.ContainsKey("centro_mm")) rel["centro"] = Rel(it["centro_mm"]);
                    if (rel.Count > 0) it["carimbo_mm"] = rel;
                }
            }
            f["numero"] = sh.SheetNumber;
            Gravar(System.IO.Path.Combine(pasta, "folhas", Arquivo(sh.SheetNumber + " " + sh.Name) + ".json"), f);
            nFolhas++;
        } catch (Exception ex) { resumo.Add("ERRO na folha " + sh.SheetNumber + ": " + ex.Message); }
    }
    resumo.Add("FOLHAS: " + nFolhas + " lidas.");
}

// tipos usados (junta com o que já existir de rodadas anteriores por partes: cada rodada grava o seu arquivo)
Gravar(System.IO.Path.Combine(pasta, "tipos", "tipos_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".json"), tipos);
resumo.Add("TIPOS: " + tipos.Count + " registrados.");
resumo.Add("Tempo: " + (DateTime.Now - t0).TotalSeconds.ToString("0", ci) + " s. Nada foi alterado no modelo.");
System.IO.File.AppendAllText(System.IO.Path.Combine(pasta, "resumo.txt"), string.Join(Environment.NewLine, resumo) + Environment.NewLine + Environment.NewLine, new System.Text.UTF8Encoding(false));
return string.Join("\n", resumo);
