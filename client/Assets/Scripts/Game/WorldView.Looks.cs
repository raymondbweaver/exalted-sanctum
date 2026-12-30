using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class WorldView
    {
        private const int ItemDataSlots = 28;

        public static void ApplyStats(WorldObject o, ObjectStats s)
        {
            o.LookVersion++;
            foreach (var v in s.Stats)
            {
                if (v.IsText)
                {
                    if (v.Type == StatsType.Name) o.Name = v.Str;
                    else if (v.Type == StatsType.InvData9 && o.Info != null && o.Info.Class == "Pet") o.Name = v.Str;
                    else if (v.Type == StatsType.Guild) o.Guild = v.Str ?? "";
                    else if (v.Type == StatsType.DungeonModifiers) o.DungeonMods = v.Str;
                    else if (v.Type >= StatsType.InvData0 && v.Type <= StatsType.InvData11)
                    {
                        int slot = v.Type - StatsType.InvData0;
                        if (o.ItemData == null) { o.ItemData = new ItemDataInfo[ItemDataSlots]; o.ItemDataRaw = new string[ItemDataSlots]; }
                        if (!string.Equals(o.ItemDataRaw[slot], v.Str)) { o.ItemDataRaw[slot] = v.Str; o.ItemData[slot] = ItemDataInfo.Parse(v.Str); }
                    }
                    else if (v.Type == StatsType.BackpackData)
                    {
                        if (o.ItemData == null) { o.ItemData = new ItemDataInfo[ItemDataSlots]; o.ItemDataRaw = new string[ItemDataSlots]; }
                        var parts = (v.Str ?? "").Split('\u001e');
                        for (int k = 0; k < ItemDataSlots - 12; k++)
                        {
                            string json = k < parts.Length ? parts[k] : "{}";
                            if (!string.Equals(o.ItemDataRaw[12 + k], json)) { o.ItemDataRaw[12 + k] = json; o.ItemData[12 + k] = ItemDataInfo.Parse(json); }
                        }
                    }
                }
                else
                {
                    o.Stats[v.Type] = v.Int;
                    if (StatValue.IsQuickSlot(v.Type)) o.QuickCounts[v.Type - StatsType.QuickSlot0] = v.Second;
                }
            }
            if (Current != null) Current.UpdateLook(o);
        }

        private static int Stat(WorldObject o, StatsType type, int fallback) { int v; return o.Stats.TryGetValue(type, out v) ? v : fallback; }

        private void UpdateLook(WorldObject o)
        {
            o.LookVersion++;
            if (o.Info == null || o.Renderer == null) return;
            if (IsMerchant(o)) { UpdateMerchandise(o); return; }
            int tex1 = Stat(o, StatsType.Texture1, o.Info.Tex1), tex2 = Stat(o, StatsType.Texture2, o.Info.Tex2), skin = Stat(o, StatsType.Skin, -1);
            if (o.Info.Class == "Pet") skin = Stat(o, StatsType.PetSkin, -1);
            if (o.IsSelf && dyePreview != null)
            {
                if (dyePreview.HasTex1) tex1 = dyePreview.Tex1;
                if (dyePreview.HasTex2) tex2 = dyePreview.Tex2;
            }
            if (SetLookHidden(o)) skin = Stat(o, StatsType.BaseSkin, -1);
            if (o.IsSelf && skinPreview > 0) skin = skinPreview;
            bool hexChange = HexLook(o, ref skin, ref tex1, ref tex2);
            if (PetStasisLook(o, ref skin)) hexChange = true;
            int style = Stat(o, StatsType.PresentationStyle, 0);
            if (style != o.ShownStyle) { o.ShownStyle = style; RunStyle(o, style); }
            int alt = o.StyleAlt >= 0 ? o.StyleAlt : Stat(o, StatsType.AltTextureIndex, 0);
            if (tex1 == o.ShownTex1 && tex2 == o.ShownTex2 && skin == o.ShownSkin && alt == o.ShownAlt) return;
            int burst;
            if (skin != o.ShownSkin && o.ShownSkin != -1 && skin > 0 && !hexChange && data.SetSkinColors.TryGetValue(skin, out burst))
            {
                SetSkinBursts++;
                Fx.LevelUp(o, new Color(((burst >> 16) & 255) / 255f, ((burst >> 8) & 255) / 255f, (burst & 255) / 255f));
            }
            o.ShownTex1 = tex1; o.ShownTex2 = tex2; o.ShownSkin = skin; o.ShownAlt = alt;
            var picture = o.Info.TextureFor(o.Id);
            TextureRef altPicture;
            if (alt != 0 && o.Info.AltTextures != null && o.Info.AltTextures.TryGetValue(alt, out altPicture)) picture = altPicture;
            ObjectInfo worn;
            if (skin > 0 && data.Objects.TryGetValue(skin, out worn) && worn.Texture.IsValid) picture = worn.Texture;
            o.ClearPicture = picture.Sheet == "invisible";
            if (picture.Animated)
            {
                var anim = CharAnim.Get(sheets, picture.Sheet, picture.Index, tex1, tex2);
                if (anim != null) o.Anim = anim;
                return;
            }
            if (o.Flat && !o.Info.DrawOnGround) return;
            o.Anim = null;
            o.BaseSprite = sheets.Get(picture.Sheet, picture.Index, !o.Flat);
            ShowPicture(o, o.BaseSprite);
        }

        private List<int> hexForms;

        private bool HexLook(WorldObject o, ref int skin, ref int tex1, ref int tex2)
        {
            bool wasHex = o.HexSkin != 0 && o.ShownSkin == o.HexSkin;
            if (!o.Info.IsPlayer || (Stat(o, StatsType.Effects, 0) & (1 << 27)) == 0) { o.HexSkin = 0; return wasHex; }
            if (o.HexSkin == 0)
            {
                if (hexForms == null)
                {
                    hexForms = new List<int>();
                    foreach (var info in data.Objects.Values) if (info.Group == "Hexable" && info.Texture.IsValid) hexForms.Add(info.Type);
                    hexForms.Sort();
                }
                if (hexForms.Count == 0) return wasHex;
                o.HexSkin = hexForms[Random.Range(0, hexForms.Count)];
            }
            skin = o.HexSkin; tex1 = 0; tex2 = 0;
            return true;
        }

        public const int DisabledPetSkin = 0x8090;
        private const int FxStasis = 1 << 21, FxStasisImmune = 1 << 22;

        private bool PetStasisLook(WorldObject o, ref int skin)
        {
            int fx = o.Info.Class == "Pet" ? Stat(o, StatsType.Effects, 0) : 0;
            o.StasisGrey = (fx & FxStasis) != 0;
            if ((fx & (FxStasis | FxStasisImmune)) == 0) return o.ShownSkin == DisabledPetSkin && skin != DisabledPetSkin;
            skin = DisabledPetSkin;
            return o.ShownSkin != DisabledPetSkin;
        }

        private static void RunStyle(WorldObject o, int style)
        {
            o.StyleAlt = -1; o.StyleAnim = null; o.StyleArcane = null; o.StyleOffMap = false;
            StyleDef sd;
            if (style == 0 || o.Info.Styles == null || !o.Info.Styles.TryGetValue(style, out sd)) return;
            foreach (var step in sd.Steps)
            {
                AnimDef anim;
                string arcane;
                if (step.Action == "SetAltTexture") o.StyleAlt = step.AltTextureId;
                else if (step.Action == "SetHud") o.StyleOffMap = !step.Visible;
                else if (step.Action == "SetArcaneStyle" && step.AnimId != null && o.Info.ArcaneStyleIds != null && o.Info.ArcaneStyleIds.TryGetValue(step.AnimId, out arcane))
                    o.StyleArcane = arcane;
                else if (step.Action == "SetAnimation" && step.AnimId != null && o.Info.NamedAnimations != null && o.Info.NamedAnimations.TryGetValue(step.AnimId, out anim))
                {
                    o.StyleAnim = anim; o.StyleAnimPlays = step.Plays; o.StyleAnimPeriodMs = step.PeriodMs;
                    o.StyleAnimStartMs = (int)(Time.time * 1000f);
                }
            }
        }

        private ObjectInfo dyePreview;
        private int skinPreview = -1;
        private static readonly Dictionary<Sprite, Sprite> merchandiseSprites = new Dictionary<Sprite, Sprite>();
        private static bool IsMerchant(WorldObject o) { return o.Info != null && o.Info.Class == "Merchant" && !o.SellsNothing; }

        private void UpdateMerchandise(WorldObject merchant)
        {
            int type = Stat(merchant, StatsType.MerchantMerchandiseType, -1);
            if (type == merchant.ShownMerchandise) return;
            if (merchant.ShownMerchandise == -1 && Stat(merchant, StatsType.MerchantRemainingMinute, -1) == int.MaxValue) merchant.AppearStart = Time.time;
            merchant.ShownMerchandise = type;
            ObjectInfo item; Sprite picture = null;
            if (data.Objects.TryGetValue(type, out item) && item.Texture.IsValid)
            {
                var source = sheets.Picture(item);
                if (source != null && !merchandiseSprites.TryGetValue(source, out picture))
                {
                    picture = Sprite.Create(source.texture, source.rect, new Vector2(0.5f, 0f), source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                    merchandiseSprites[source] = picture;
                }
            }
            merchant.BaseSprite = picture; ShowPicture(merchant, picture);
        }

        private void UpdateShopPreview(WorldObject player)
        {
            dyePreview = null; skinPreview = -1;
            if (player == null) return;
            float distance = 1f;
            foreach (var merchant in near)
            {
                if (!IsMerchant(merchant)) continue;
                float d = (merchant.Position - player.Position).sqrMagnitude;
                if (d >= distance) continue;
                distance = d; dyePreview = null; skinPreview = -1;
                ObjectInfo item, worn;
                if (!data.Objects.TryGetValue(Stat(merchant, StatsType.MerchantMerchandiseType, -1), out item)) continue;
                foreach (var activation in item.Activates)
                {
                    if (activation.Kind == "Dye") dyePreview = item;
                    else if (activation.Kind == "UnlockSkin")
                    {
                        int skin = (int)activation.Number("skinType", -1f);
                        if (data.Objects.TryGetValue(skin, out worn) && worn.PlayerClass == player.Type) skinPreview = skin;
                    }
                }
            }
            UpdateLook(player);
        }

        public Sprite PictureOf(WorldObject o)
        {
            if (o.Anim != null && o.Anim.Portrait != null) return o.Anim.PortraitNow;
            return o.Info != null && o.Info.Texture.IsValid ? sheets.Picture(o.Info) : null;
        }

        private void UpdateEffects(float dt)
        {
            for (int i = 0; i < near.Count; i++)
            {
                var o = near[i];
                if (o.Dead || o.Unseen) continue;
                if (o.Info != null && (o.Info.Effect.Length > 0 || o.Info.AltEffects != null) && o.Go != null) Fx.Emit(o, dt);
                int fx, fx2;
                if (o.Go != null && ((o.Stats.TryGetValue(StatsType.Effects, out fx) && (fx & (1 << 17)) != 0) ||
                    (o.Stats.TryGetValue(StatsType.Effects2, out fx2) && (fx2 & CombatSystem.Fx2Energized) != 0)))
                    Fx.Healing(o, dt);
                else o.HealingClock = 0f;
            }
            FrameLog.Site("fx:emit");
            Fx.Update(dt);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
