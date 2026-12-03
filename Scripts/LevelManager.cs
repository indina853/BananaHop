using System;
using System.Collections.Generic;
using Godot;

namespace BabyMonkey;

public enum PickupKind
{
    None,
    Banana,
    RipeBanana,
    Coin,
    Pepper,
    Gem
}

public sealed class LevelItem : IPoolable
{
    public string Name;
    public string Prefab;
    public float X;
    public float Y;
    public float WorldX;
    public float WorldY;
    public string Frame;
    public string Sheet;
    public bool IsObstacle;
    public bool IsPickup;
    public bool IsTerrain;
    public PickupKind PickupType;
    public float ScaleX = 1.0f;
    public float ScaleY = 1.0f;
    public float BoundsW = 40.0f;
    public float BoundsH = 40.0f;
    public float BoundsXOff;
    public float BoundsYOff;
    public string Sound;
    public List<string[]> Fragments = new List<string[]>();
    public bool Collected;
    public bool Exploded;

    public void Reset()
    {
        Name = null;
        Prefab = null;
        X = 0.0f;
        Y = 0.0f;
        WorldX = 0.0f;
        WorldY = 0.0f;
        Frame = null;
        Sheet = null;
        IsObstacle = false;
        IsPickup = false;
        IsTerrain = false;
        PickupType = PickupKind.None;
        ScaleX = 1.0f;
        ScaleY = 1.0f;
        BoundsW = 40.0f;
        BoundsH = 40.0f;
        BoundsXOff = 0.0f;
        BoundsYOff = 0.0f;
        Sound = null;
        Fragments = null;
        Collected = false;
        Exploded = false;
    }
}

public sealed class DebrisFragment : IPoolable
{
    public string Frame;
    public string Sheet;
    public float X;
    public float Y;
    public float PrevX;
    public float PrevY;
    public float Vx;
    public float Vy;
    public float Angle;
    public float PrevAngle;
    public float Vrot;
    public float Life;

    public void Reset()
    {
        Frame = null;
        Sheet = null;
        X = 0.0f;
        Y = 0.0f;
        PrevX = 0.0f;
        PrevY = 0.0f;
        Vx = 0.0f;
        Vy = 0.0f;
        Angle = 0.0f;
        PrevAngle = 0.0f;
        Vrot = 0.0f;
        Life = 0.0f;
    }
}

public class LevelManager
{
    private static readonly List<string> DefaultFallbackAreas = new List<string>
    {
        "areas/bushArea.kfab",
        "areas/lowArea.kfab",
        "areas/fenceArea.kfab",
        "areas/bananasArea.kfab"
    };

    private static readonly List<string> SingleBushFallback = new List<string>
    {
        "areas/bushArea.kfab"
    };

    private static readonly List<string> HalloweenAreas = new List<string>
    {
        "areas/halloween1Area.kfab",
        "areas/halloween2Area.kfab",
        "areas/halloween3Area.kfab",
        "areas/halloween4Area.kfab",
        "areas/halloween5Area.kfab",
        "areas/halloween6Area.kfab",
        "areas/halloween7Area.kfab",
        "areas/halloween8Area.kfab",
        "areas/halloween9Area.kfab",
        "areas/pumpkinArea.kfab",
        "areas/doublePumpkinArea.kfab",
        "areas/bananasPumpkinArea.kfab"
    };

    private static readonly List<string> ChristmasAreas = new List<string>
    {
        "areas/xmas1Area.kfab",
        "areas/xmas2Area.kfab",
        "areas/xmas3Area.kfab",
        "areas/xmas4Area.kfab",
        "areas/xmas5Area.kfab",
        "areas/xmas6Area.kfab",
        "areas/xmas7Area.kfab",
        "areas/xmas8Area.kfab",
        "areas/xmas9Area.kfab"
    };

    private static readonly List<string> BonusGemAreas = new List<string>
    {
        "areas/midBoostGemsArea.kfab",
        "areas/boostGemsArea.kfab",
        "areas/boostGemsArea2.kfab",
        "areas/boostGemsArea3.kfab",
        "areas/boostGemsArea4.kfab",
        "areas/boostGemsArea5.kfab",
        "areas/boostGemsArea6.kfab",
        "areas/boostGemsArea7.kfab",
        "areas/boostGemsArea8.kfab",
        "areas/boostGemsArea9.kfab",
        "areas/boostGemsArea10.kfab",
        "areas/boostGemsArea11.kfab",
        "areas/boostGemsArea12.kfab",
        "areas/boostGemsArea13.kfab",
        "areas/boostGemsArea14.kfab",
        "areas/boostGemsArea15.kfab",
        "areas/boostGemsArea16.kfab",
        "areas/boostGemsArea17.kfab",
        "areas/heartGemsArea.kfab",
        "areas/smileyGemsArea.kfab",
        "areas/bonus1Area.kfab",
        "areas/bonus2Area.kfab",
        "areas/bonus3Area.kfab",
        "areas/bonus4Area.kfab",
        "areas/bonus5Area.kfab",
        "areas/bonus6Area.kfab"
    };

    private readonly AssetManager _assetMgr;
    private readonly RandomNumberGenerator _rng = new RandomNumberGenerator();
    private readonly Dictionary<string, List<LevelItem>> _areasData = new Dictionary<string, List<LevelItem>>();
    private readonly ObjectPool<LevelItem> _itemPool = new ObjectPool<LevelItem>(128);
    private readonly ObjectPool<DebrisFragment> _fragmentPool = new ObjectPool<DebrisFragment>(64);
    private int _pacingCounter;

    public float GroundY { get; set; } = 240.0f;
    public SeasonType Season { get; set; } = SeasonType.Default;

    public List<float> DifficultyTimes { get; } = new List<float>();
    public List<List<List<string>>> PotentialAreas { get; } = new List<List<List<string>>>();
    public List<LevelItem> ActiveEntities { get; } = new List<LevelItem>(64);
    public List<LevelItem> ActiveTerrains { get; } = new List<LevelItem>(32);
    public List<DebrisFragment> ActiveFragments { get; } = new List<DebrisFragment>(32);

    public float CurrentWorldX { get; private set; }
    public float PrevWorldX { get; private set; }
    public float NextSpawnX { get; private set; }
    public int DifficultyLevel { get; private set; }
    public float ElapsedTime { get; private set; }

    public LevelManager(AssetManager assetMgr)
    {
        _assetMgr = assetMgr;
        _rng.Randomize();
        LoadMetadata();
    }

    private static string GetPrefabFn(Dictionary<string, object> beh)
    {
        if (beh.TryGetValue("kPrefabBehavior", out object pbObj) && pbObj is Dictionary<string, object> pb)
        {
            if (pb.TryGetValue("data", out object dObj))
            {
                if (dObj is Dictionary<string, object> d)
                {
                    if (d.TryGetValue("prefabFileName", out object fn))
                    {
                        return fn?.ToString();
                    }
                    if (d.TryGetValue("data", out object innerObj) && innerObj is Dictionary<string, object> inner)
                    {
                        if (inner.TryGetValue("prefabFileName", out object ifn))
                        {
                            return ifn?.ToString();
                        }
                    }
                }
            }
        }
        return null;
    }

    private static Dictionary<string, object> GetSpatialData(Dictionary<string, object> beh)
    {
        if (beh.TryGetValue("kSpatialBehavior", out object sbObj) && sbObj is Dictionary<string, object> sb)
        {
            if (sb.TryGetValue("data", out object dObj) && dObj is Dictionary<string, object> d)
            {
                if (d.TryGetValue("data", out object innerObj) && innerObj is Dictionary<string, object> inner)
                {
                    return inner;
                }
                return d;
            }
        }
        return new Dictionary<string, object>();
    }

    private void LoadMetadata()
    {
        string pPath = ProjectSettings.GlobalizePath("res://assets/Areas.kfab");
        object parsed = PlistParser.Parse(pPath);
        if (parsed is not Dictionary<string, object> root)
        {
            return;
        }

        if (root.TryGetValue("behaviors", out object behObj) && behObj is Dictionary<string, object> beh)
        {
            if (beh.TryGetValue("kCCNodeBehavior", out object nbObj) && nbObj is Dictionary<string, object> nb)
            {
                if (nb.TryGetValue("data", out object dObj) && dObj is Dictionary<string, object> d)
                {
                    if (d.TryGetValue("data", out object innerObj) && innerObj is Dictionary<string, object> inner)
                    {
                        if (inner.TryGetValue("difficultyTimes", out object dtObj) && dtObj is List<object> dtList)
                        {
                            foreach (object item in dtList)
                            {
                                DifficultyTimes.Add(Convert.ToSingle(item));
                            }
                        }

                        if (inner.TryGetValue("potentialPrefabItems", out object ppObj) && ppObj is List<object> ppList)
                        {
                            foreach (object groupObj in ppList)
                            {
                                List<List<string>> groupList = new List<List<string>>();
                                if (groupObj is List<object> subList)
                                {
                                    foreach (object subObj in subList)
                                    {
                                        List<string> areaList = new List<string>();
                                        if (subObj is List<object> strList)
                                        {
                                            foreach (object strObj in strList)
                                            {
                                                areaList.Add(strObj.ToString());
                                            }
                                        }
                                        groupList.Add(areaList);
                                    }
                                }
                                PotentialAreas.Add(groupList);
                            }
                        }
                    }
                }
            }
        }

        foreach (List<List<string>> group in PotentialAreas)
        {
            foreach (List<string> sub in group)
            {
                foreach (string areaFn in sub)
                {
                    if (!_areasData.ContainsKey(areaFn))
                    {
                        _areasData[areaFn] = ParseAreaFile(areaFn);
                    }
                }
            }
        }

        if (!_areasData.ContainsKey("areas/emptyLowArea.kfab"))
        {
            _areasData["areas/emptyLowArea.kfab"] = ParseAreaFile("areas/emptyLowArea.kfab");
        }
        if (!_areasData.ContainsKey("areas/lowArea.kfab"))
        {
            _areasData["areas/lowArea.kfab"] = ParseAreaFile("areas/lowArea.kfab");
        }
    }

    public List<LevelItem> ParseAreaFile(string relPath)
    {
        string globalPath = ProjectSettings.GlobalizePath($"res://assets/{relPath}");
        object parsed = PlistParser.Parse(globalPath);
        if (parsed is not Dictionary<string, object> root)
        {
            return new List<LevelItem>();
        }

        List<LevelItem> items = new List<LevelItem>();
        if (!root.TryGetValue("children", out object childrenObj) || childrenObj is not List<object> children)
        {
            return items;
        }

        foreach (object childObj in children)
        {
            if (childObj is not Dictionary<string, object> child)
            {
                continue;
            }

            Dictionary<string, object> beh = child.ContainsKey("behaviors") ? child["behaviors"] as Dictionary<string, object> : null;
            if (beh == null)
            {
                continue;
            }

            string prefabFn = GetPrefabFn(beh);
            Dictionary<string, object> spat = GetSpatialData(beh);
            float? cx = spat.ContainsKey("x") ? Convert.ToSingle(spat["x"]) : null;
            float? cy = spat.ContainsKey("y") ? Convert.ToSingle(spat["y"]) : null;
            float scaleX = spat.ContainsKey("scaleX") ? Convert.ToSingle(spat["scaleX"]) : 1.0f;
            float scaleY = spat.ContainsKey("scaleY") ? Convert.ToSingle(spat["scaleY"]) : 1.0f;

            if (string.IsNullOrEmpty(prefabFn))
            {
                continue;
            }

            string pGlobal = ProjectSettings.GlobalizePath($"res://assets/{prefabFn}");
            object pParsed = PlistParser.Parse(pGlobal);
            if (pParsed is not Dictionary<string, object> pRoot)
            {
                continue;
            }

            if (pRoot.TryGetValue("children", out object pChildrenObj) && pChildrenObj is List<object> pChildren && pChildren.Count > 0)
            {
                foreach (object pcObj in pChildren)
                {
                    if (pcObj is not Dictionary<string, object> pc)
                    {
                        continue;
                    }

                    Dictionary<string, object> pcBeh = pc.ContainsKey("behaviors") ? pc["behaviors"] as Dictionary<string, object> : null;
                    if (pcBeh == null)
                    {
                        continue;
                    }

                    Dictionary<string, object> pcSpat = GetSpatialData(pcBeh);
                    float px = pcSpat.ContainsKey("x") ? Convert.ToSingle(pcSpat["x"]) : 0.0f;
                    float py = pcSpat.ContainsKey("y") ? Convert.ToSingle(pcSpat["y"]) : 0.0f;

                    Dictionary<string, object> pcImg = pcBeh.ContainsKey("kImageBehavior") && pcBeh["kImageBehavior"] is Dictionary<string, object> ib ? ib : null;
                    if (pcImg != null && pcImg.TryGetValue("data", out object ibd) && ibd is Dictionary<string, object> ibdDict)
                    {
                        if (ibdDict.TryGetValue("data", out object inner) && inner is Dictionary<string, object> innerDict)
                        {
                            pcImg = innerDict;
                        }
                        else
                        {
                            pcImg = ibdDict;
                        }
                    }

                    string frame = pcImg?.ContainsKey("frameName") == true ? pcImg["frameName"]?.ToString() : null;
                    string sheet = pcImg?.ContainsKey("spriteSheetFileName") == true ? pcImg["spriteSheetFileName"]?.ToString() : null;

                    if (!string.IsNullOrEmpty(frame))
                    {
                        float finalX = (cx ?? 0.0f) + px;
                        float finalY = (cy ?? 0.0f) + py;
                        float pScaleX = pcSpat.ContainsKey("scaleX") ? Convert.ToSingle(pcSpat["scaleX"]) : scaleX;
                        float pScaleY = pcSpat.ContainsKey("scaleY") ? Convert.ToSingle(pcSpat["scaleY"]) : scaleY;

                        items.Add(new LevelItem
                        {
                            Name = pc.ContainsKey("name") ? pc["name"]?.ToString() : "Terrain",
                            Prefab = prefabFn,
                            X = finalX,
                            Y = finalY,
                            Frame = frame,
                            Sheet = sheet,
                            IsObstacle = false,
                            IsPickup = false,
                            IsTerrain = true,
                            ScaleX = pScaleX,
                            ScaleY = pScaleY,
                            BoundsW = 40.0f,
                            BoundsH = 40.0f
                        });
                    }
                }
            }
            else
            {
                Dictionary<string, object> pBeh = pRoot.ContainsKey("behaviors") ? pRoot["behaviors"] as Dictionary<string, object> : null;
                if (pBeh == null)
                {
                    continue;
                }

                Dictionary<string, object> pImg = pBeh.ContainsKey("kImageBehavior") && pBeh["kImageBehavior"] is Dictionary<string, object> ib ? ib : null;
                if (pImg != null && pImg.TryGetValue("data", out object ibd) && ibd is Dictionary<string, object> ibdDict)
                {
                    if (ibdDict.TryGetValue("data", out object inner) && inner is Dictionary<string, object> innerDict)
                    {
                        pImg = innerDict;
                    }
                    else
                    {
                        pImg = ibdDict;
                    }
                }

                string frame = pImg?.ContainsKey("frameName") == true ? pImg["frameName"]?.ToString() : null;
                string sheet = pImg?.ContainsKey("spriteSheetFileName") == true ? pImg["spriteSheetFileName"]?.ToString() : null;

                Dictionary<string, object> pSpat = GetSpatialData(pBeh);
                float px = pSpat.ContainsKey("x") ? Convert.ToSingle(pSpat["x"]) : 0.0f;
                float py = pSpat.ContainsKey("y") ? Convert.ToSingle(pSpat["y"]) : 0.0f;

                float finalX = cx ?? px;
                float finalY = cy ?? py;

                Dictionary<string, object> obsData = pBeh.ContainsKey("kbmObstacleBehavior") && pBeh["kbmObstacleBehavior"] is Dictionary<string, object> ob ? ob : null;
                if (obsData != null && obsData.TryGetValue("data", out object obd) && obd is Dictionary<string, object> obdDict)
                {
                    if (obdDict.TryGetValue("data", out object inner) && inner is Dictionary<string, object> innerDict)
                    {
                        obsData = innerDict;
                    }
                    else
                    {
                        obsData = obdDict;
                    }
                }

                Dictionary<string, object> itemData = pBeh.ContainsKey("kbmSceneItemBehavior") && pBeh["kbmSceneItemBehavior"] is Dictionary<string, object> sib ? sib : null;
                if (itemData != null && itemData.TryGetValue("data", out object sibd) && sibd is Dictionary<string, object> sibdDict)
                {
                    if (sibdDict.TryGetValue("data", out object inner) && inner is Dictionary<string, object> innerDict)
                    {
                        itemData = innerDict;
                    }
                    else
                    {
                        itemData = sibdDict;
                    }
                }

                bool isTerrain = pBeh.ContainsKey("bmTerrainBehavior");
                string lowerPfn = prefabFn.ToLowerInvariant();
                bool isObstacle = obsData != null || lowerPfn.Contains("obstacle") || lowerPfn.Contains("fence") || lowerPfn.Contains("bush") || lowerPfn.Contains("cactus") || lowerPfn.Contains("pumpkin") || lowerPfn.Contains("campfire") || lowerPfn.Contains("easteregg") || lowerPfn.Contains("hamster") || lowerPfn.Contains("hay") || lowerPfn.Contains("hazard") || lowerPfn.Contains("sandcastle") || lowerPfn.Contains("scarecrow") || lowerPfn.Contains("scat") || lowerPfn.Contains("spider") || lowerPfn.Contains("stonehead") || lowerPfn.Contains("trex") || lowerPfn.Contains("unicorn") || lowerPfn.Contains("waste") || lowerPfn.Contains("candy") || lowerPfn.Contains("ghost") || lowerPfn.Contains("zombie") || lowerPfn.Contains("witch") || lowerPfn.Contains("tombstone") || lowerPfn.Contains("xmas") || lowerPfn.Contains("gate");
                bool isPickup = !isObstacle && (pBeh.ContainsKey("itemPickupBonus") || lowerPfn.Contains("powerup") || lowerPfn.Contains("banana") || lowerPfn.Contains("coin") || lowerPfn.Contains("pepper") || lowerPfn.Contains("gem") || lowerPfn.Contains("diamond"));
                PickupKind pickupType = PickupKind.None;
                if (isPickup)
                {
                    if (lowerPfn.Contains("banana"))
                    {
                        pickupType = lowerPfn.Contains("ripe") ? PickupKind.RipeBanana : PickupKind.Banana;
                    }
                    else if (lowerPfn.Contains("coin"))
                    {
                        pickupType = PickupKind.Coin;
                    }
                    else if (lowerPfn.Contains("pepper"))
                    {
                        pickupType = PickupKind.Pepper;
                    }
                    else if (lowerPfn.Contains("gem") || lowerPfn.Contains("diamond"))
                    {
                        pickupType = PickupKind.Gem;
                    }
                }

                if (!string.IsNullOrEmpty(sheet) && sheet.EndsWith(".plist", StringComparison.OrdinalIgnoreCase))
                {
                    sheet = string.Concat(sheet.AsSpan(0, sheet.Length - 6), ".kss");
                }
                if (string.IsNullOrEmpty(sheet) && (lowerPfn.Contains("gem") || lowerPfn.Contains("diamond") || lowerPfn.Contains("pepper")))
                {
                    sheet = "peppergems.kss";
                }
                if (string.IsNullOrEmpty(frame))
                {
                    if (lowerPfn.Contains("biggem"))
                    {
                        frame = "biggem.png";
                        sheet = "peppergems.kss";
                    }
                    else if (lowerPfn.Contains("smallpinkgem"))
                    {
                        frame = "smallpinkgem.png";
                        sheet = "peppergems.kss";
                    }
                    else if (lowerPfn.Contains("smallgem"))
                    {
                        frame = "smallgem.png";
                        sheet = "peppergems.kss";
                    }
                    else if (lowerPfn.Contains("gem") || lowerPfn.Contains("diamond"))
                    {
                        frame = "diamond.png";
                        sheet = "peppergems.kss";
                    }
                }

                string sound = null;
                if (obsData != null)
                {
                    sound = obsData.ContainsKey("destructableSoundEffect") ? obsData["destructableSoundEffect"]?.ToString() : null;
                    if (string.IsNullOrEmpty(sound))
                    {
                        if (lowerPfn.Contains("cake"))
                        {
                            sound = "cake.wav";
                        }
                        else if (lowerPfn.Contains("camp") || lowerPfn.Contains("fire"))
                        {
                            sound = "campfire.wav";
                        }
                        else if (lowerPfn.Contains("cone") || lowerPfn.Contains("hazard"))
                        {
                            sound = "cone.wav";
                        }
                        else if (lowerPfn.Contains("egg") || lowerPfn.Contains("easter"))
                        {
                            sound = "egg.wav";
                        }
                        else if (lowerPfn.Contains("candy"))
                        {
                            sound = "halloween_candy.wav";
                        }
                        else if (lowerPfn.Contains("scarecrow"))
                        {
                            sound = "halloween_scarecrow.wav";
                        }
                        else if (lowerPfn.Contains("spider"))
                        {
                            sound = "halloween_spider.wav";
                        }
                        else if (lowerPfn.Contains("zombie"))
                        {
                            sound = "halloween_zombie.wav";
                        }
                        else if (lowerPfn.Contains("witch"))
                        {
                            sound = "witch.wav";
                        }
                        else if (lowerPfn.Contains("tomb"))
                        {
                            sound = "bones.wav";
                        }
                        else if (lowerPfn.Contains("hamster"))
                        {
                            sound = "hamster.wav";
                        }
                        else if (lowerPfn.Contains("sand"))
                        {
                            sound = "sand.wav";
                        }
                        else if (lowerPfn.Contains("stone"))
                        {
                            sound = "stonehead.wav";
                        }
                        else if (lowerPfn.Contains("toxic") || lowerPfn.Contains("waste"))
                        {
                            sound = "toxicwaste.wav";
                        }
                        else if (lowerPfn.Contains("fence") || lowerPfn.Contains("gate"))
                        {
                            sound = "fence.wav";
                        }
                        else if (lowerPfn.Contains("bush"))
                        {
                            sound = "bush.wav";
                        }
                        else if (lowerPfn.Contains("pumpkin"))
                        {
                            sound = "pumpkin.wav";
                        }
                        else if (lowerPfn.Contains("hay"))
                        {
                            sound = "hay.wav";
                        }
                        else if (lowerPfn.Contains("cactus"))
                        {
                            sound = "splat8.wav";
                        }
                    }
                }

                List<string[]> fragments = new List<string[]>();
                string explFn = obsData?.ContainsKey("explosionPrefabFileName") == true ? obsData["explosionPrefabFileName"]?.ToString() : null;
                if (string.IsNullOrEmpty(explFn))
                {
                    if (lowerPfn.Contains("cake")) explFn = "obstacles/cake_explode.kfab";
                    else if (lowerPfn.Contains("camp") || lowerPfn.Contains("fire")) explFn = "obstacles/campfire_explode.kfab";
                    else if (lowerPfn.Contains("egg") || lowerPfn.Contains("easter")) explFn = "obstacles/easterEgg_explode.kfab";
                    else if (lowerPfn.Contains("hamster")) explFn = "obstacles/hamster_explode.kfab";
                    else if (lowerPfn.Contains("cone") || lowerPfn.Contains("hazard")) explFn = "obstacles/hazardCone_explode.kfab";
                    else if (lowerPfn.Contains("hay")) explFn = "obstacles/haystack_explode.kfab";
                    else if (lowerPfn.Contains("sand")) explFn = "obstacles/sandCastle_explode.kfab";
                    else if (lowerPfn.Contains("scarecrow")) explFn = "obstacles/scarecrow_explode.kfab";
                    else if (lowerPfn.Contains("scat")) explFn = "obstacles/scat_explode.kfab";
                    else if (lowerPfn.Contains("stone")) explFn = "obstacles/stoneHead_explode.kfab";
                    else if (lowerPfn.Contains("toxic") || lowerPfn.Contains("waste")) explFn = "obstacles/toxicWaste_explode.kfab";
                    else if (lowerPfn.Contains("trex") || lowerPfn.Contains("t_rex")) explFn = "obstacles/tRex_explode.kfab";
                    else if (lowerPfn.Contains("unicorn")) explFn = "obstacles/unicorn_explode.kfab";
                    else if (lowerPfn.Contains("witch")) explFn = "obstacles/witch_explode.kfab";
                    else if (lowerPfn.Contains("zombie")) explFn = "obstacles/zombie_explode.kfab";
                    else if (lowerPfn.Contains("spider")) explFn = "obstacles/spider_explode.kfab";
                    else if (lowerPfn.Contains("candycane")) explFn = "obstacles/xmasCandyCane_explode.kfab";
                    else if (lowerPfn.Contains("lamp")) explFn = "obstacles/xmasLamp_explode.kfab";
                    else if (lowerPfn.Contains("presents")) explFn = "obstacles/xmasPresents_explode.kfab";
                    else if (lowerPfn.Contains("snowman")) explFn = "obstacles/xmasSnowMan_explode.kfab";
                    else if (lowerPfn.Contains("tree")) explFn = "obstacles/xmasTree_explode.kfab";
                    else if (lowerPfn.Contains("pumpkin")) explFn = "obstacles/pumpkin_explode.kfab";
                    else if (lowerPfn.Contains("bush")) explFn = "obstacles/bush_explode.kfab";
                    else if (lowerPfn.Contains("fence") || lowerPfn.Contains("gate")) explFn = "obstacles/fence_explode.kfab";
                    else if (lowerPfn.Contains("barrel")) explFn = "obstacles/barrelCactus_explode.kfab";
                    else if (lowerPfn.Contains("prickley")) explFn = "obstacles/prickleyPearCactus_explode.kfab";
                    else if (lowerPfn.Contains("saguaro")) explFn = "obstacles/saguaro_explode.kfab";
                }
                if (!string.IsNullOrEmpty(explFn))
                {
                    string explGlobal = ProjectSettings.GlobalizePath($"res://assets/{explFn}");
                    object eParsed = PlistParser.Parse(explGlobal);
                    if (eParsed is Dictionary<string, object> eRoot && eRoot.TryGetValue("children", out object ecObj) && ecObj is List<object> ecList)
                    {
                        foreach (object ecItem in ecList)
                        {
                            if (ecItem is Dictionary<string, object> ecDict && ecDict.ContainsKey("name") && ecDict["name"]?.ToString() == "kPhysics")
                            {
                                if (ecDict.TryGetValue("children", out object ebObj) && ebObj is List<object> ebList)
                                {
                                    foreach (object ebItem in ebList)
                                    {
                                        if (ebItem is Dictionary<string, object> ebDict && ebDict.TryGetValue("behaviors", out object ebbObj) && ebbObj is Dictionary<string, object> ebb)
                                        {
                                            if (ebb.TryGetValue("kImageBehavior", out object ebImgObj) && ebImgObj is Dictionary<string, object> ebImg)
                                            {
                                                if (ebImg.TryGetValue("data", out object ebd) && ebd is Dictionary<string, object> ebdDict)
                                                {
                                                    if (ebdDict.TryGetValue("data", out object inner) && inner is Dictionary<string, object> innerDict)
                                                    {
                                                        ebdDict = innerDict;
                                                    }
                                                    string fFrame = ebdDict.ContainsKey("frameName") ? ebdDict["frameName"]?.ToString() : null;
                                                    string fSheet = ebdDict.ContainsKey("spriteSheetFileName") ? ebdDict["spriteSheetFileName"]?.ToString() : null;
                                                    if (!string.IsNullOrEmpty(fFrame))
                                                    {
                                                        fragments.Add([fFrame, fSheet]);
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                float bw = 0.0f;
                float bh = 0.0f;
                float bxOff = 0.0f;
                float byOff = 0.0f;

                if (obsData != null)
                {
                    if (obsData.ContainsKey("boundsWidth"))
                    {
                        bw = Convert.ToSingle(obsData["boundsWidth"]);
                    }
                    if (obsData.ContainsKey("boundsHeight"))
                    {
                        bh = Convert.ToSingle(obsData["boundsHeight"]);
                    }
                    if (obsData.ContainsKey("boundsXOffset"))
                    {
                        bxOff = Convert.ToSingle(obsData["boundsXOffset"]);
                    }
                    if (obsData.ContainsKey("boundsYOffset"))
                    {
                        byOff = Convert.ToSingle(obsData["boundsYOffset"]);
                    }
                }
                else if (itemData != null)
                {
                    if (itemData.ContainsKey("boundsWidth"))
                    {
                        bw = Convert.ToSingle(itemData["boundsWidth"]);
                    }
                    if (itemData.ContainsKey("boundsHeight"))
                    {
                        bh = Convert.ToSingle(itemData["boundsHeight"]);
                    }
                    if (itemData.ContainsKey("boundsXOffset"))
                    {
                        bxOff = Convert.ToSingle(itemData["boundsXOffset"]);
                    }
                    if (itemData.ContainsKey("boundsYOffset"))
                    {
                        byOff = Convert.ToSingle(itemData["boundsYOffset"]);
                    }
                }

                if (bw <= 0.0f || bh <= 0.0f)
                {
                    SpriteFrameData sfd = _assetMgr.GetFrame(frame, sheet);
                    if (sfd != null)
                    {
                        bw = sfd.Size.X;
                        bh = sfd.Size.Y;
                    }
                    else
                    {
                        bw = 48.0f;
                        bh = 48.0f;
                    }
                }

                items.Add(new LevelItem
                {
                    Name = child.ContainsKey("name") ? child["name"]?.ToString() : "Entity",
                    Prefab = prefabFn,
                    X = finalX,
                    Y = finalY,
                    Frame = frame,
                    Sheet = sheet,
                    IsObstacle = isObstacle,
                    IsPickup = isPickup,
                    IsTerrain = isTerrain,
                    PickupType = pickupType,
                    ScaleX = scaleX,
                    ScaleY = scaleY,
                    BoundsW = bw,
                    BoundsH = bh,
                    BoundsXOff = bxOff,
                    BoundsYOff = byOff,
                    Sound = sound,
                    Fragments = fragments
                });
            }
        }

        return items;
    }

    public void Reset()
    {
        for (int i = 0; i < ActiveEntities.Count; i++)
        {
            _itemPool.Return(ActiveEntities[i]);
        }
        ActiveEntities.Clear();

        for (int i = 0; i < ActiveTerrains.Count; i++)
        {
            _itemPool.Return(ActiveTerrains[i]);
        }
        ActiveTerrains.Clear();

        for (int i = 0; i < ActiveFragments.Count; i++)
        {
            _fragmentPool.Return(ActiveFragments[i]);
        }
        ActiveFragments.Clear();

        CurrentWorldX = 0.0f;
        PrevWorldX = 0.0f;
        NextSpawnX = 0.0f;
        DifficultyLevel = 0;
        ElapsedTime = 0.0f;
        _pacingCounter = 0;

        SpawnSafeStartArea();
        SpawnSafeStartArea();

        for (int i = 0; i < 3; i++)
        {
            SpawnNextArea();
        }
    }

    public void CapturePreviousState()
    {
        PrevWorldX = CurrentWorldX;
        for (int i = 0; i < ActiveFragments.Count; i++)
        {
            DebrisFragment f = ActiveFragments[i];
            f.PrevX = f.X;
            f.PrevY = f.Y;
            f.PrevAngle = f.Angle;
        }
    }

    private LevelItem RentItemFromTemplate(LevelItem item, bool forceNonObstacle)
    {
        LevelItem inst = _itemPool.Rent();
        inst.Name = item.Name;
        inst.Prefab = item.Prefab;
        inst.X = item.X;
        inst.Y = item.Y;
        inst.WorldX = NextSpawnX + item.X;
        inst.WorldY = item.Y;
        inst.Frame = item.Frame;
        inst.Sheet = item.Sheet;
        inst.IsObstacle = !forceNonObstacle && item.IsObstacle;
        inst.IsPickup = item.IsPickup;
        inst.IsTerrain = item.IsTerrain;
        inst.PickupType = item.PickupType;
        inst.ScaleX = item.ScaleX;
        inst.ScaleY = item.ScaleY;
        inst.BoundsW = item.BoundsW;
        inst.BoundsH = item.BoundsH;
        inst.BoundsXOff = item.BoundsXOff;
        inst.BoundsYOff = item.BoundsYOff;
        inst.Sound = item.Sound;
        inst.Fragments = item.Fragments;
        inst.Collected = false;
        inst.Exploded = false;
        return inst;
    }

    private void SpawnSafeStartArea()
    {
        string chosen = "areas/lowArea.kfab";
        if (!_areasData.TryGetValue(chosen, out List<LevelItem> items))
        {
            items = ParseAreaFile(chosen);
            _areasData[chosen] = items;
        }

        for (int i = 0; i < items.Count; i++)
        {
            LevelItem item = items[i];
            if (item.IsObstacle)
            {
                continue;
            }

            LevelItem inst = RentItemFromTemplate(item, true);
            if (inst.IsTerrain)
            {
                ActiveTerrains.Add(inst);
            }
            else
            {
                ActiveEntities.Add(inst);
            }
        }

        NextSpawnX += 480.0f;
    }

    private List<string> GetCandidateAreas()
    {
        if (PotentialAreas.Count == 0)
        {
            return DefaultFallbackAreas;
        }

        int dIdx = Mathf.Clamp(DifficultyLevel, 0, PotentialAreas.Count - 1);
        List<List<string>> group = PotentialAreas[dIdx];
        if (group.Count == 0)
        {
            return SingleBushFallback;
        }

        int subIdx = _rng.RandiRange(0, group.Count - 1);
        return group[subIdx];
    }

    public void SetSeed(ulong seed)
    {
        _rng.Seed = seed;
    }

    public void SpawnNextArea()
    {
        List<string> candidates = GetCandidateAreas();
        string chosen;
        _pacingCounter++;

        if (_pacingCounter % 7 == 0 && BonusGemAreas.Count > 0)
        {
            chosen = BonusGemAreas[_rng.RandiRange(0, BonusGemAreas.Count - 1)];
        }
        else if (Season == SeasonType.Halloween && _rng.Randf() < 0.55f && HalloweenAreas.Count > 0)
        {
            chosen = HalloweenAreas[_rng.RandiRange(0, HalloweenAreas.Count - 1)];
        }
        else if (Season == SeasonType.Christmas && _rng.Randf() < 0.55f && ChristmasAreas.Count > 0)
        {
            chosen = ChristmasAreas[_rng.RandiRange(0, ChristmasAreas.Count - 1)];
        }
        else if (_pacingCounter % 4 == 0 && _areasData.ContainsKey("areas/lowArea.kfab"))
        {
            chosen = "areas/lowArea.kfab";
        }
        else
        {
            chosen = candidates.Count > 0 ? candidates[_rng.RandiRange(0, candidates.Count - 1)] : "areas/bushArea.kfab";
        }

        if (!_areasData.TryGetValue(chosen, out List<LevelItem> items))
        {
            items = ParseAreaFile(chosen);
            _areasData[chosen] = items;
        }

        for (int i = 0; i < items.Count; i++)
        {
            LevelItem inst = RentItemFromTemplate(items[i], false);
            if (inst.IsTerrain)
            {
                ActiveTerrains.Add(inst);
            }
            else
            {
                ActiveEntities.Add(inst);
            }
        }

        NextSpawnX += 480.0f;
    }

    public void Update(float dt, float speed)
    {
        ElapsedTime += dt;
        float moveDist = speed * dt;
        CurrentWorldX += moveDist;

        float timeAcc = 0.0f;
        for (int i = 0; i < DifficultyTimes.Count; i++)
        {
            timeAcc += DifficultyTimes[i];
            if (ElapsedTime < timeAcc)
            {
                DifficultyLevel = i;
                break;
            }
        }

        while (NextSpawnX - CurrentWorldX < 1200.0f)
        {
            SpawnNextArea();
        }

        for (int i = ActiveEntities.Count - 1; i >= 0; i--)
        {
            LevelItem e = ActiveEntities[i];
            if (e.WorldX - CurrentWorldX < -300.0f || e.Collected || e.Exploded)
            {
                ActiveEntities.RemoveAt(i);
                _itemPool.Return(e);
            }
        }

        for (int i = ActiveTerrains.Count - 1; i >= 0; i--)
        {
            LevelItem t = ActiveTerrains[i];
            if (t.WorldX - CurrentWorldX < -600.0f)
            {
                ActiveTerrains.RemoveAt(i);
                _itemPool.Return(t);
            }
        }

        for (int i = ActiveFragments.Count - 1; i >= 0; i--)
        {
            DebrisFragment f = ActiveFragments[i];
            f.X += f.Vx * dt;
            f.Y += f.Vy * dt;
            f.Vy += 800.0f * dt;
            f.Angle += f.Vrot * dt;
            f.Life -= dt;
            if (f.Life <= 0.0f)
            {
                ActiveFragments.RemoveAt(i);
                _fragmentPool.Return(f);
            }
        }
    }

    public void ExplodeObstacle(LevelItem obs)
    {
        obs.Exploded = true;
        if (!string.IsNullOrEmpty(obs.Sound))
        {
            _assetMgr.PlaySound(obs.Sound);
        }

        float ox = obs.WorldX - CurrentWorldX;
        float oy = GroundY - obs.BoundsH * 0.5f;

        if (obs.Fragments != null && obs.Fragments.Count > 0)
        {
            for (int i = 0; i < obs.Fragments.Count; i++)
            {
                string[] frag = obs.Fragments[i];
                DebrisFragment df = _fragmentPool.Rent();
                df.Frame = frag[0];
                df.Sheet = frag[1];
                df.X = ox;
                df.Y = oy;
                df.PrevX = ox;
                df.PrevY = oy;
                df.Vx = _rng.RandfRange(-140.0f, 180.0f);
                df.Vy = _rng.RandfRange(-350.0f, -150.0f);
                df.Angle = _rng.RandfRange(0.0f, Mathf.Pi * 2.0f);
                df.PrevAngle = df.Angle;
                df.Vrot = _rng.RandfRange(-Mathf.Pi * 2.5f, Mathf.Pi * 2.5f);
                df.Life = 1.5f;
                ActiveFragments.Add(df);
            }
        }
        else if (!string.IsNullOrEmpty(obs.Frame))
        {
            for (int i = 0; i < 3; i++)
            {
                DebrisFragment df = _fragmentPool.Rent();
                df.Frame = obs.Frame;
                df.Sheet = obs.Sheet;
                df.X = ox;
                df.Y = oy;
                df.PrevX = ox;
                df.PrevY = oy;
                df.Vx = _rng.RandfRange(-140.0f, 180.0f);
                df.Vy = _rng.RandfRange(-300.0f, -120.0f);
                df.Angle = _rng.RandfRange(0.0f, Mathf.Pi * 2.0f);
                df.PrevAngle = df.Angle;
                df.Vrot = _rng.RandfRange(-Mathf.Pi * 2.5f, Mathf.Pi * 2.5f);
                df.Life = 1.0f;
                ActiveFragments.Add(df);
            }
        }
    }

    public Rect2 GetObstacleCollider(LevelItem obs)
    {
        float ox = obs.WorldX - CurrentWorldX;
        string key = (obs.Prefab ?? obs.Frame ?? "").ToLowerInvariant();

        float colW;
        float colH;
        float xOff = obs.BoundsXOff;
        float yOff = obs.BoundsYOff;

        if (key.Contains("fence"))
        {
            colW = 44.0f;
            colH = 68.0f;
        }
        else if (key.Contains("bush"))
        {
            colW = 46.0f;
            colH = 36.0f;
        }
        else if (key.Contains("hay"))
        {
            colW = 74.0f;
            colH = 62.0f;
        }
        else if (key.Contains("camp") || key.Contains("fire"))
        {
            colW = 52.0f;
            colH = 38.0f;
        }
        else if (key.Contains("cactus"))
        {
            colW = 34.0f;
            colH = 40.0f;
        }
        else if (key.Contains("pumpkin"))
        {
            colW = 36.0f;
            colH = 34.0f;
        }
        else if (key.Contains("egg"))
        {
            colW = 48.0f;
            colH = 58.0f;
        }
        else if (key.Contains("cake"))
        {
            colW = 54.0f;
            colH = 56.0f;
        }
        else if (key.Contains("cone"))
        {
            colW = 30.0f;
            colH = 38.0f;
        }
        else if (key.Contains("sand"))
        {
            colW = 50.0f;
            colH = 42.0f;
        }
        else if (key.Contains("waste"))
        {
            colW = 38.0f;
            colH = 44.0f;
        }
        else if (key.Contains("tomb"))
        {
            colW = 38.0f;
            colH = 54.0f;
        }
        else if (key.Contains("snowman"))
        {
            colW = 46.0f;
            colH = 60.0f;
        }
        else if (key.Contains("tree"))
        {
            colW = 52.0f;
            colH = 78.0f;
        }
        else if (key.Contains("present"))
        {
            colW = 56.0f;
            colH = 42.0f;
        }
        else if (key.Contains("saguaro"))
        {
            colW = 42.0f;
            colH = 96.0f;
        }
        else if (key.Contains("trex"))
        {
            colW = 120.0f;
            colH = 90.0f;
        }
        else if (key.Contains("unicorn"))
        {
            colW = 70.0f;
            colH = 75.0f;
        }
        else
        {
            colW = obs.BoundsW > 0 ? obs.BoundsW * 0.70f : 40.0f;
            colH = obs.BoundsH > 0 ? obs.BoundsH * 0.70f : 40.0f;
        }

        return new Rect2(ox - colW * 0.5f + xOff, GroundY - colH + yOff, colW, colH);
    }

    public Rect2 GetPickupCollider(LevelItem item)
    {
        float ix = item.WorldX - CurrentWorldX;
        float alt = Mathf.Clamp(item.WorldY - 140.0f, 25.0f, 120.0f);
        float itemY = GroundY - alt;

        float triggerSize;
        switch (item.PickupType)
        {
            case PickupKind.Pepper:
                triggerSize = 44.0f;
                break;
            case PickupKind.RipeBanana:
                triggerSize = 44.0f;
                break;
            case PickupKind.Banana:
                triggerSize = 42.0f;
                break;
            case PickupKind.Gem:
                triggerSize = 38.0f;
                break;
            case PickupKind.Coin:
            default:
                triggerSize = 38.0f;
                break;
        }

        return new Rect2(ix - triggerSize * 0.5f, itemY - triggerSize * 0.5f, triggerSize, triggerSize);
    }

    public void Draw(CanvasItem canvas, float interpAlpha = 1.0f, float viewWidth = 640.0f)
    {
        float t = Mathf.Clamp(interpAlpha, 0.0f, 1.0f);
        float renderWorldX = Mathf.Lerp(PrevWorldX, CurrentWorldX, t);
        float cullMinX = -320.0f;
        float cullMaxX = viewWidth + 320.0f;

        for (int i = 0; i < ActiveTerrains.Count; i++)
        {
            LevelItem ter = ActiveTerrains[i];
            float tx = ter.WorldX - renderWorldX;
            if (tx < cullMinX || tx > cullMaxX || string.IsNullOrEmpty(ter.Frame))
            {
                continue;
            }

            SpriteFrameData spr = _assetMgr.GetFrame(ter.Frame, ter.Sheet);
            if (spr?.Texture == null)
            {
                continue;
            }

            Vector2 sz = spr.DrawSize;
            float ty = GroundY - 16.0f;
            Vector2 terDrawSz = new Vector2(sz.X + 1.0f, sz.Y);
            if (ter.ScaleX < 0)
            {
                Transform2D xform = new Transform2D(0.0f, new Vector2(ter.ScaleX, 1.0f), 0.0f, new Vector2(tx, ty));
                canvas.DrawSetTransformMatrix(xform);
                canvas.DrawTextureRect(spr.Texture, new Rect2(new Vector2(-sz.X * 0.5f, 0.0f), terDrawSz), false);
                canvas.DrawSetTransformMatrix(Transform2D.Identity);
            }
            else
            {
                canvas.DrawTextureRect(spr.Texture, new Rect2(new Vector2(tx - sz.X * 0.5f, ty), terDrawSz), false);
            }
        }

        for (int i = 0; i < ActiveEntities.Count; i++)
        {
            LevelItem ent = ActiveEntities[i];
            if (ent.Collected || ent.Exploded || string.IsNullOrEmpty(ent.Frame))
            {
                continue;
            }

            float ex = ent.WorldX - renderWorldX;
            if (ex < cullMinX || ex > cullMaxX)
            {
                continue;
            }

            SpriteFrameData spr = _assetMgr.GetFrame(ent.Frame, ent.Sheet);
            if (spr?.Texture == null)
            {
                continue;
            }

            Vector2 sz = spr.DrawSize;
            Vector2 pos;
            if (ent.IsObstacle)
            {
                pos = new Vector2(ex - sz.X * 0.5f, GroundY - sz.Y);
            }
            else
            {
                float alt = Mathf.Clamp(ent.WorldY - 140.0f, 25.0f, 120.0f);
                float itemY = GroundY - alt;
                pos = new Vector2(ex - sz.X * 0.5f, itemY - sz.Y * 0.5f);
            }

            if (ent.ScaleX < 0)
            {
                Transform2D xform = new Transform2D(0.0f, new Vector2(ent.ScaleX, 1.0f), 0.0f, new Vector2(ex, pos.Y + sz.Y * 0.5f));
                canvas.DrawSetTransformMatrix(xform);
                canvas.DrawTextureRect(spr.Texture, new Rect2(-sz * 0.5f, sz), false);
                canvas.DrawSetTransformMatrix(Transform2D.Identity);
            }
            else
            {
                canvas.DrawTextureRect(spr.Texture, new Rect2(pos, sz), false);
            }
        }

        for (int i = 0; i < ActiveFragments.Count; i++)
        {
            DebrisFragment frag = ActiveFragments[i];
            if (string.IsNullOrEmpty(frag.Frame))
            {
                continue;
            }

            SpriteFrameData spr = _assetMgr.GetFrame(frag.Frame, frag.Sheet);
            if (spr?.Texture == null)
            {
                continue;
            }

            float fx = Mathf.Lerp(frag.PrevX, frag.X, t);
            float fy = Mathf.Lerp(frag.PrevY, frag.Y, t);
            float fAngle = Mathf.Lerp(frag.PrevAngle, frag.Angle, t);
            Vector2 sz = spr.DrawSize;
            Transform2D xform = new Transform2D(fAngle, new Vector2(fx, fy));
            canvas.DrawSetTransformMatrix(xform);
            canvas.DrawTextureRect(spr.Texture, new Rect2(-sz * 0.5f, sz), false);
            canvas.DrawSetTransformMatrix(Transform2D.Identity);
        }
    }
}
