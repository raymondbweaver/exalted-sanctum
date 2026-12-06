<Objects>
  <!--@exalt Object id="Orb of Sweet Demise" type="0x132" from="equip" sha="07dcc648" -->
  <!--@exalt Object id="HoneyScepter" type="0x136" from="equip" sha="15dd1c43" -->
  <!--@exalt Object id="Marble Seal" type="0x0243" from="equip" sha="a2113d77" -->
  <!--@exalt Object id="Quiver of the Shadows" type="0x024d" from="equip" sha="88505b2b" -->
  <!--@exalt Object id="Skull of Corrupted Souls" type="0x0250" from="equip" sha="a5255567" -->
  <!--@exalt Object id="Cloak of Bloody Surprises" type="0x0257" from="equip" sha="7df62989" -->
  <!--@exalt Object id="TricksterST1" type="0x0259" from="equip" sha="97e2cf9c" -->
  <!--@exalt Object id="Tome of Holy Furor" type="0x260" from="equip" sha="fbeb190a" -->
  <!--@exalt Object id="Helm of the Immortal" type="0x262" from="equip" sha="174e240f" -->
  <!--@exalt Object id="Seal of Divine Focus" type="0x264" from="equip" sha="087464c8" -->
  <!--@exalt Object id="Peppermint Wakizashi" type="0x265" from="equip" sha="c370a348" -->
  <!--@exalt Object id="Onhit Projectiles Short 1" type="0x44b" from="equip" sha="cc03ebe5" -->
  <!--@exalt Object id="Onhit Projectiles Short 2" type="0x44c" from="equip" sha="b2a3263b" -->
  <!--@exalt Object id="Onhit Projectiles Short 3" type="0x44d" from="equip" sha="28e4aaad" -->
  <!--@exalt Object id="Onhit Projectiles Short 4" type="0x44e" from="equip" sha="cbdba507" -->
  <!--@exalt Object id="Onhit Projectiles Short 5" type="0x44f" from="equip" sha="80bccd58" -->
  <!--@exalt Object id="Onhit Projectiles Mid 1" type="0x450" from="equip" sha="f094f964" -->
  <!--@exalt Object id="Onhit Projectiles Mid 2" type="0x451" from="equip" sha="c9d3131c" -->
  <!--@exalt Object id="Onhit Projectiles Mid 3" type="0x452" from="equip" sha="c40a76f7" -->
  <!--@exalt Object id="Onhit Projectiles Mid 4" type="0x453" from="equip" sha="a1aef488" -->
  <!--@exalt Object id="Onhit Projectiles Mid 5" type="0x454" from="equip" sha="23c168a5" -->
  <!--@exalt Object id="Onhit Projectiles Long 1" type="0x455" from="equip" sha="9e1b9097" -->
  <!--@exalt Object id="Onhit Projectiles Long 2" type="0x456" from="equip" sha="4d413158" -->
  <!--@exalt Object id="Onhit Projectiles Long 3" type="0x457" from="equip" sha="34e77538" -->
  <!--@exalt Object id="Onhit Projectiles Long 4" type="0x458" from="equip" sha="0e36065a" -->
  <!--@exalt Object id="Onhit Projectiles Long 5" type="0x459" from="equip" sha="60e5f41e" -->
  <!--@exalt Object id="Scarab Projectiles" type="0x47D" from="equip" sha="e746fdcb" -->
  <Object type="0x047f" id="Tome of the Mushroom Tribes">
      <Class>Equipment</Class>
      <Item />
      <Texture xOffset="2" yOffset="0">
        <File>d2LofiObjEmbed</File>
        <Index>0x141</Index>
      </Texture>
      <SlotType>4</SlotType>
      <Description>A long-lost druid's tome that catalogs medicinal mushrooms. It also has many pocket spaces that contain spore samples, which can be made fully grown through incantations.</Description>
      <ActivateOnEquip amount="6" stat="DEX">IncrementStat</ActivateOnEquip>
      <ActivateOnEquip amount="6" stat="SPD">IncrementStat</ActivateOnEquip>
      <Sound>spell/fire_spray</Sound>
      <ExtraTooltipData>
        <EffectInfo name="On Ability use:" description="" />
        <EffectInfo name="" description="Create a Healing Mushroom that lasts 6 seconds." />
        <EffectInfo name="While within range" description="Grants 90HP/s Healing effect" />
        <EffectInfo name="Range" description="6" />
      </ExtraTooltipData>
      <Activate objectId="Healing Shroom" throwTime="0" color="0xff1919">ObjectToss</Activate>
      <MpCost>130</MpCost>
      <Usable />
      <BagType>6</BagType>
      <XPBonus>7</XPBonus>
      <Soulbound />
      <Labels>EQUIPMENT,ABILITY,TOME,UT,TAB_UT,POWERTIER_S,XPBONUS,MPCOST,ORG_FUNGAL</Labels>
      </Object>
  <!--@exalt Object id="Crystal Shield" type="0x0499" from="equip" sha="37c3fdd4" -->
  <!--@exalt Object id="PaladinST1" type="0x04a6" from="equip" sha="a06be7de" -->
  <!--@exalt Object id="Crystallised Fang's Venom" type="0x04b0" from="equip" sha="99e67d11" -->
  <!--@exalt Object id="Cave Dweller Trap" type="0x04b2" from="equip" sha="9ae9c0ce" -->
  <!--@exalt Object id="Sporous Spray Spell" type="0x04b3" from="equip" sha="3fe0617e" -->
  <!--@exalt Object id="Echoes Prism" type="0x04b6" from="equip" sha="0b1cdf56" -->
  <!--@exalt Object id="Skull of Corrupted Souls Shiny" type="0x4BB" from="equip" sha="b812edea" -->
  <!--@exalt Object id="Double Vision Darts Shiny" type="0x4BD" from="equip" sha="52f26a37" -->
  <!--@exalt Object id="tD Seal Shiny" type="0x4BE" from="equip" sha="6a3ebc50" -->
  <!--@exalt Object id="HSorcererST1" type="0x4c5" from="equip" sha="9df265bd" -->
  <!--@exalt Object id="Crystal Shield Shiny" type="0x4FD" from="equip" sha="014a71c9" -->
  <Object type="0x4FE" id="Tome of the Mushroom Tribes Shiny">
      <DisplayId>Tome of the Mushroom Tribes</DisplayId>
      <InventoryAnimation />
      <Item />
      <Class>Equipment</Class>
      <Texture xOffset="2" yOffset="0">
        <File>lofiObjShiny</File>
        <Index>45</Index>
      </Texture>
      <SlotType>4</SlotType>
      <Description>A long-lost druid's tome that catalogs medicinal mushrooms. It also has many pocket spaces that contain spore samples, which can be made fully grown through incantations.</Description>
      <ActivateOnEquip amount="6" stat="DEX">IncrementStat</ActivateOnEquip>
      <ActivateOnEquip amount="6" stat="SPD">IncrementStat</ActivateOnEquip>
      <Sound>spell/fire_spray</Sound>
      <ExtraTooltipData>
        <EffectInfo name="On Ability use:" description="" />
        <EffectInfo name="" description="Create a Healing Mushroom that lasts 6 seconds." />
        <EffectInfo name="While within range" description="Grants 90HP/s Healing effect" />
        <EffectInfo name="Range" description="6" />
      </ExtraTooltipData>
      <Activate objectId="Healing Shroom Shiny" throwTime="0" color="0xff1919">ObjectToss</Activate>
      <MpCost>130</MpCost>
      <Usable />
      <BagType>6</BagType>
      <XPBonus>7</XPBonus>
      <Soulbound />
      <Labels>EQUIPMENT,ABILITY,TOME,UT,TAB_UT,POWERTIER_S,XPBONUS,MPCOST,ORG_FUNGAL,SHINY</Labels>
      </Object>
  <!--@exalt Object id="Midnight Star Shiny" type="0x530" from="equip" sha="b9c52183" -->
  <!--@exalt Object id="Wavecrest Concertina Shiny" type="0x531" from="equip" sha="ca38363c" -->
  <!--@exalt Object id="Cursed Canopic Jar" type="0x564" from="equip" sha="71ce3c58" -->
  <!--@exalt Object id="An Ancient's Embrace" type="0x565" from="equip" sha="43522b1f" -->
  <!--@exalt Object id="Cobra Serpentis Scroll" type="0x566" from="equip" sha="86d8d79b" -->
  <!--@exalt Object id="Quintessential Quiver" type="0x579" from="equip" sha="a40c8167" -->
  <!--@exalt Object id="Tome of Forbidden Knowledge" type="0x57d" from="equip" sha="978b4fc7" -->
  <!--@exalt Object id="Scholar's Seal" type="0x57e" from="equip" sha="a1ad509e" -->
  <!--@exalt Object id="Ronin's Wakizashi" type="0x57f" from="equip" sha="f0550103" -->
  <!--@exalt Object id="Refraction Cloak" type="0x589" from="equip" sha="3dbf6866" -->
  <!--@exalt Object id="Fractured Gemstone Wakizashi" type="0x58a" from="equip" sha="34d55a4e" -->
  <!--@exalt Object id="Star of Enlightenment" type="0x58d" from="equip" sha="9261c87d" -->
  <!--@exalt Object id="Sentinel's Sidearm Shiny" type="0x5F8" from="equip" sha="94c9ad7c" -->
  <!--@exalt Object id="Prism of Dire Instability Shiny" type="0x5FA" from="equip" sha="4493066f" -->
  <!--@exalt Object id="Deadly Keg Shiny" type="0x5FB" from="equip" sha="4afdecc5" -->
  <!--@exalt Object id="Enchantment Orb Shiny" type="0x5FC" from="equip" sha="bf7f698f" -->
  <!--@exalt Object id="Ghost Ship's Bell" type="0x6F4" from="equip" sha="773ea5df" -->
  <!--@exalt Object id="Skullish Remains of Esben" type="0x767" from="equip" sha="bc2c5f21" -->
  <!--@exalt Object id="Heart of Gold Prism" type="0x0770" from="equip" sha="ee2eddb0" -->
  <!--@exalt Object id="S15WizardST1" type="0x775" from="equip" sha="0b613a05" -->
  <!--@exalt Object id="pD Spell" type="0x7a1" from="equip" sha="d193a901" -->
  <!--@exalt Object id="pD Tome" type="0x7b8" from="equip" sha="88eac17b" -->
  <!--@exalt Object id="pD Scepter" type="0x7b9" from="equip" sha="3177b275" -->
  <!--@exalt Object id="Quartermaster Scabbard Shiny" type="0x7DF" from="equip" sha="8446b00f" -->
  <!--@exalt Object id="Crystal Mace Shiny" type="0x7E2" from="equip" sha="2d97ad4d" -->
  <!--@exalt Object id="Shield of Flowing Clarity Shiny" type="0x7F2" from="equip" sha="9213d543" -->
  <!--@exalt Object id="Wakizashi of Eastern Winds Shiny" type="0x7F4" from="equip" sha="a5a5bee6" -->
  <!--@exalt Object id="pD Spell Shiny" type="0x7F6" from="equip" sha="096dcf99" -->
  <!--@exalt Object id="Primal Arcana Shiny" type="0x7F9" from="equip" sha="cd3bfb01" -->
  <!--@exalt Object id="Primal Arcana Proc Shiny" type="0x7FA" from="equip" sha="c7e4de6a" -->
  <!--@exalt Object id="Enchantment Orb" type="0x83f" from="equip" sha="f5d86b0f" -->
  <!--@exalt Object id="Helm of the Swift Bunny" type="0x8a8" from="equip" sha="6e387a53" -->
  <!--@exalt Object id="Vitamine Buster" type="0x8a9" from="equip" sha="f031e55d" -->
  <!--@exalt Object id="EH Hivemaster Helm" type="0x08b1" from="equip" sha="6e805191" -->
  <!--@exalt Object id="HuntressST1" type="0x08f8" from="equip" sha="d30b3a37" -->
  <!--@exalt Object id="Skull of Endless Torment" type="0x911" from="equip" sha="431dc9d0" -->
  <!--@exalt Object id="Prism of Dancing Swords" type="0x912" from="equip" sha="5f3dc61a" -->
  <!--@exalt Object id="Midnight Star" type="0x916" from="equip" sha="7b86f477" -->
  <!--@exalt Object id="Strike Amulet" type="0x9d2" from="equip" sha="d9347db7" -->
  <!--@exalt Object id="NecroST1" type="0x9dd" from="equip" sha="4c349220" -->
  <!--@exalt Object id="Cnidaria Rod" type="0x9fc" from="equip" sha="4f74865d" -->
  <Object type="0x9fd" id="Bottled Medusozoan">
      <Class>Equipment</Class>
      <Item />
      <SlotType>18</SlotType>
      <Usable />
      <Texture>
        <File>cnidarianReefObjects8x8</File>
        <Index>0x09</Index>
      </Texture>
      <Description>A youthful jellyfish taken from the reefs of the ocean realms, residing within a coralglass jar.</Description>
      <ExtraTooltipData>
        <EffectInfo name="Effect" description="Tosses a friendly cnidarian" />
        <EffectInfo name="Poison" description="2500 damage over 3 seconds within 3.5-4.5 squares" />
        <EffectInfo name="" description="1.5 seconds to throw" />
      </ExtraTooltipData>
      <Activate objectId="CR Friendly Cnidarian" color="0xFFA447">ObjectToss</Activate>
      <MpCost>100</MpCost>
      <ActivateOnEquip stat="DEX" amount="4">IncrementStat</ActivateOnEquip>
      <ActivateOnEquip stat="DEF" amount="2">IncrementStat</ActivateOnEquip>
      <BagType>6</BagType>
      <XPBonus>7</XPBonus>
      <Labels>EQUIPMENT,ABILITY,POISON,UT,TAB_UT,POWERTIER_A,XPBONUS,MPCOST,ORG_REEF</Labels>
      </Object>
  <!--@exalt Object id="Wooden Shield" type="0xa08" from="equip" sha="4acc9c7b" -->
  <!--@exalt Object id="Iron Shield" type="0xa09" from="equip" sha="fde6a242" -->
  <!--@exalt Object id="Steel Shield" type="0xa0a" from="equip" sha="2174e594" -->
  <!--@exalt Object id="Golden Shield" type="0xa0b" from="equip" sha="adcbb379" -->
  <!--@exalt Object id="Mithril Shield" type="0xa0c" from="equip" sha="52deb709" -->
  <!--@exalt Object id="Fire Spray Spell" type="0xa2e" from="equip" sha="ab67045d" -->
  <!--@exalt Object id="Fire Nova Spell" type="0xa2f" from="equip" sha="86315d29" -->
  <!--@exalt Object id="Magic Nova Spell" type="0xa30" from="equip" sha="74f2fa44" -->
  <!--@exalt Object id="Healing Tome" type="0x0a31" from="equip" sha="86f48455" -->
  <!--@exalt Object id="Spirit Salve Tome" type="0x0a32" from="equip" sha="eadc50cd" -->
  <!--@exalt Object id="Tome of Renewing" type="0x0a33" from="equip" sha="d1c5c642" -->
  <!--@exalt Object id="Snake Skin Shield" type="0xa40" from="equip" sha="86a55ade" -->
  <!--@exalt Object id="Suspension Orb" type="0xa42" from="equip" sha="9b3f9f2e" -->
  <!--@exalt Object id="Imprisonment Orb" type="0xa43" from="equip" sha="afe70079" -->
  <!--@exalt Object id="Neutralization Orb" type="0xa44" from="equip" sha="5c3acb81" -->
  <!--@exalt Object id="Timelock Orb" type="0xa45" from="equip" sha="4cadf761" -->
  <!--@exalt Object id="Banishment Orb" type="0xa46" from="equip" sha="1847ce45" -->
  <!--@exalt Object id="Seal of the Initiate" type="0xa52" from="equip" sha="2400cdf7" -->
  <!--@exalt Object id="Seal of the Seeker" type="0xa53" from="equip" sha="5bba12c7" -->
  <!--@exalt Object id="Seal of the Divine" type="0xa54" from="equip" sha="f43b3e47" -->
  <!--@exalt Object id="Seal of the Holy Warrior" type="0xa55" from="equip" sha="03e5807e" -->
  <!--@exalt Object id="Cloak of Shadows" type="0xa56" from="equip" sha="7f240eee" -->
  <!--@exalt Object id="Cloak of Darkness" type="0xa57" from="equip" sha="5ed319d6" -->
  <!--@exalt Object id="Cloak of Speed" type="0xa58" from="equip" sha="572f52fe" -->
  <!--@exalt Object id="Cloak of the Red Agent" type="0xa59" from="equip" sha="6ba91458" -->
  <!--@exalt Object id="Cloak of the Planewalker" type="0xa5a" from="equip" sha="d98f706f" -->
  <!--@exalt Object id="Tome of Divine Favor" type="0x0a5b" from="equip" sha="be8c6a4f" -->
  <!--@exalt Object id="Magic Quiver" type="0xa61" from="equip" sha="8b0ce06c" -->
  <!--@exalt Object id="Reinforced Quiver" type="0xa62" from="equip" sha="e50f9ffa" -->
  <!--@exalt Object id="Iron Quiver" type="0xa63" from="equip" sha="bebc9089" -->
  <!--@exalt Object id="Magesteel Quiver" type="0xa64" from="equip" sha="1c3da116" -->
  <!--@exalt Object id="Golden Quiver" type="0xa65" from="equip" sha="cdfac334" -->
  <!--@exalt Object id="Combat Helm" type="0xa66" from="equip" sha="f591dffc" -->
  <!--@exalt Object id="Bronze Helm" type="0xa67" from="equip" sha="3dd6ee57" -->
  <!--@exalt Object id="Black Iron Helm" type="0xa68" from="equip" sha="bcf6dbf7" -->
  <!--@exalt Object id="Red Iron Helm" type="0xa69" from="equip" sha="7dffc803" -->
  <!--@exalt Object id="Steel Helm" type="0xa6a" from="equip" sha="ffdaae78" -->
  <!--@exalt Object id="Golden Helm" type="0xa6b" from="equip" sha="4846dcd8" -->
  <!--@exalt Object id="Centipede Poison" type="0xaa3" from="equip" sha="6b4e88ef" -->
  <!--@exalt Object id="Spider Venom" type="0xaa4" from="equip" sha="bd64e068" -->
  <!--@exalt Object id="Pit Viper Poison" type="0xaa5" from="equip" sha="56a8c0c0" -->
  <!--@exalt Object id="Stingray Poison" type="0xaa6" from="equip" sha="5c3df680" -->
  <!--@exalt Object id="Felwasp Toxin" type="0xaa7" from="equip" sha="01df7081" -->
  <!--@exalt Object id="Nightwing Venom" type="0xaa8" from="equip" sha="31839e3d" -->
  <!--@exalt Object id="Necrotic Skull" type="0xaaa" from="equip" sha="d5bcbde5" -->
  <!--@exalt Object id="Breathtaker Skull" type="0xaab" from="equip" sha="09c9f2b0" -->
  <!--@exalt Object id="Heartstealer Skull" type="0xaac" from="equip" sha="472b98a8" -->
  <!--@exalt Object id="Soul Siphon Skull" type="0xaad" from="equip" sha="adeea358" -->
  <!--@exalt Object id="Essence Tap Skull" type="0xaae" from="equip" sha="4eaa7c50" -->
  <!--@exalt Object id="Lifedrinker Skull" type="0xaaf" from="equip" sha="d234c0db" -->
  <!--@exalt Object id="Hunting Trap" type="0xab1" from="equip" sha="7eed6eb1" -->
  <!--@exalt Object id="Wilderlands Trap" type="0xab2" from="equip" sha="2df01e87" -->
  <!--@exalt Object id="Deepforest Trap" type="0xab3" from="equip" sha="f13deb72" -->
  <!--@exalt Object id="Savage Trap" type="0xab4" from="equip" sha="72a6a630" -->
  <!--@exalt Object id="Demonhunter Trap" type="0xab5" from="equip" sha="58a80041" -->
  <!--@exalt Object id="Dragonstalker Trap" type="0xab6" from="equip" sha="760ccb03" -->
  <!--@exalt Object id="Reinforced Shield" type="0xacf" from="equip" sha="0d364471" -->
  <!--@exalt Object id="Flame Burst Spell" type="0xad4" from="equip" sha="ead93e4f" -->
  <!--@exalt Object id="Scorching Blast Spell" type="0xad5" from="equip" sha="81876238" -->
  <!--@exalt Object id="Destruction Sphere Spell" type="0xad6" from="equip" sha="900caaca" -->
  <!--@exalt Object id="Remedy Tome" type="0x0ad7" from="equip" sha="20db9aec" -->
  <!--@exalt Object id="Tome of Rejuvenation" type="0x0ad8" from="equip" sha="330c80d6" -->
  <!--@exalt Object id="Seal of the Pilgrim" type="0xad9" from="equip" sha="5a64979f" -->
  <!--@exalt Object id="Seal of the Aspirant" type="0xada" from="equip" sha="a45013b5" -->
  <!--@exalt Object id="Cloak of the Night Thief" type="0xadb" from="equip" sha="f6acdf93" -->
  <!--@exalt Object id="Elvencraft Quiver" type="0xade" from="equip" sha="a43c6158" -->
  <!--@exalt Object id="Cloak of Endless Twilight" type="0xae1" from="equip" sha="23e754bd" -->
  <!--@exalt Object id="Decoy Prism" type="0xae3" from="equip" sha="8b3eb7d5" -->
  <!--@exalt Object id="Stasis Orb" type="0xae4" from="equip" sha="28a80599" -->
  <!--@exalt Object id="Lightning Scepter" type="0xae5" from="equip" sha="90aae45e" -->
  <!--@exalt Object id="Deception Prism" type="0xb1c" from="equip" sha="47582cc6" -->
  <!--@exalt Object id="Illusion Prism" type="0xb1d" from="equip" sha="c87c4f4d" -->
  <!--@exalt Object id="Hallucination Prism" type="0xb1e" from="equip" sha="127a7655" -->
  <!--@exalt Object id="Prism of Figments" type="0xb1f" from="equip" sha="f4022acd" -->
  <!--@exalt Object id="Prism of Phantoms" type="0xb20" from="equip" sha="423cee60" -->
  <!--@exalt Object id="Colossus Shield" type="0xb22" from="equip" sha="5d760c1c" -->
  <!--@exalt Object id="Prism of Apparitions" type="0xb23" from="equip" sha="43a1f5fe" -->
  <!--@exalt Object id="Elemental Detonation Spell" type="0xb24" from="equip" sha="27e772fa" -->
  <!--@exalt Object id="Tome of Holy Guidance" type="0x0b25" from="equip" sha="d6cd1837" -->
  <!--@exalt Object id="Seal of the Blessed Champion" type="0xb26" from="equip" sha="31140a18" -->
  <!--@exalt Object id="Cloak of Ghostly Concealment" type="0xb27" from="equip" sha="50f46f95" -->
  <!--@exalt Object id="Quiver of Elvish Mastery" type="0xb28" from="equip" sha="057e7e89" -->
  <!--@exalt Object id="Helm of the Great General" type="0xb29" from="equip" sha="078b1fc5" -->
  <!--@exalt Object id="Baneserpent Poison" type="0xb2a" from="equip" sha="6a12e02c" -->
  <!--@exalt Object id="Bloodsucker Skull" type="0xb2b" from="equip" sha="64345af4" -->
  <!--@exalt Object id="Giantcatcher Trap" type="0xb2c" from="equip" sha="5a553d68" -->
  <!--@exalt Object id="Planefetter Orb" type="0xb2d" from="equip" sha="292ca847" -->
  <!--@exalt Object id="Discharge Scepter" type="0xb2e" from="equip" sha="4bd70130" -->
  <!--@exalt Object id="Thunderclap Scepter" type="0xb2f" from="equip" sha="a190525a" -->
  <!--@exalt Object id="Arcblast Scepter" type="0xb30" from="equip" sha="efc7dca5" -->
  <!--@exalt Object id="Cloudflash Scepter" type="0xb31" from="equip" sha="8ab3512e" -->
  <!--@exalt Object id="Scepter of Skybolts" type="0xb32" from="equip" sha="76c4250c" -->
  <!--@exalt Object id="Scepter of Storms" type="0xb33" from="equip" sha="58a54a66" -->
  <!--@exalt Object id="Trap of the Vile Spirit" type="0xb40" from="equip" sha="cc3b4e95" -->
  <!--@exalt Object id="Tablet of the King's Avatar" type="0xb41" from="equip" sha="e3da31eb" -->
  <!--@exalt Object id="SorcererST1" type="0xbbd" from="equip" sha="03a9ad44" -->
  <!--@exalt Object id="AssassinST1" type="0xbd9" from="equip" sha="3c3c0c2f" -->
  <!--@exalt Object id="Scepter of Rust Shiny" type="0xBE5" from="equip" sha="76e23e20" -->
  <!--@exalt Object id="Sporous Spray Spell Shiny" type="0xBE7" from="equip" sha="69d06cb8" -->
  <!--@exalt Object id="Seal of Blasphemous Prayer Shiny" type="0xBE8" from="equip" sha="7f74846c" -->
  <!--@exalt Object id="Volcanic Sheath Shiny" type="0xBE9" from="equip" sha="c337505b" -->
  <!--@exalt Object id="Seal of Blasphemous Prayer" type="0xc06" from="equip" sha="b24ae6ae" -->
  <!--@exalt Object id="Quiver of Thunder" type="0xc07" from="equip" sha="19a74230" -->
  <!--@exalt Object id="Helm of the Juggernaut" type="0xc08" from="equip" sha="a469039a" -->
  <!--@exalt Object id="Tome of Purification" type="0xc09" from="equip" sha="e684003a" -->
  <!--@exalt Object id="Orb of Conflict" type="0xc0b" from="equip" sha="8413ae57" -->
  <!--@exalt Object id="Shield of Ogmur" type="0xc0f" from="equip" sha="bbdac0bc" -->
  <!--@exalt Object id="Cracked Crystal Skull" type="0xc16" from="equip" sha="10bddecf" -->
  <!--@exalt Object id="Coral Venom Trap" type="0xc1c" from="equip" sha="7eb10b42" -->
  <!--@exalt Object id="Tome of Holy Protection" type="0xc1e" from="equip" sha="c662dc92" -->
  <!--@exalt Object id="Ghostly Prism" type="0xc2a" from="equip" sha="5f927261" -->
  <!--@exalt Object id="Scepter of Fulmination" type="0xc30" from="equip" sha="8b24fd04" -->
  <!--@exalt Object id="Basic Star" type="0xc53" from="equip" sha="ac78d2b3" -->
  <!--@exalt Object id="Four-Point Star" type="0xc54" from="equip" sha="7f3689eb" -->
  <!--@exalt Object id="Spiral Shuriken" type="0xc55" from="equip" sha="ca5607e7" -->
  <!--@exalt Object id="Silver Star" type="0xc56" from="equip" sha="d8be4aa8" -->
  <!--@exalt Object id="Wind Circle" type="0xc57" from="equip" sha="58f04202" -->
  <!--@exalt Object id="Ice Star" type="0xc58" from="equip" sha="b360998d" -->
  <!--@exalt Object id="Doom Circle" type="0xc59" from="equip" sha="0f3a9445" -->
  <!--@exalt Object id="Plague Poison" type="0xc6d" from="equip" sha="d139b0e6" -->
  <!--@exalt Object id="Ship's Wheel Shield" type="0xCE0" from="equip" sha="2d2460d6" -->
  <!--@exalt Object id="X-Marks-the-Spot Spell" type="0xCE1" from="equip" sha="0752d51f" -->
  <!--@exalt Object id="Tome of Piracy" type="0xCE2" from="equip" sha="48ec789c" -->
  <!--@exalt Object id="Brine Quiver" type="0xCE3" from="equip" sha="1d3ba8f6" -->
  <!--@exalt Object id="Crossbones Skull" type="0xCE4" from="equip" sha="cd4ad345" -->
  <!--@exalt Object id="Parrot Skeleton Scepter" type="0xCE5" from="equip" sha="16760001" -->
  <!--@exalt Object id="Prism of Dire Instability" type="0x0d42" from="equip" sha="f2d4872f" -->
  <!--@exalt Object id="Spiteful Scutum" type="0x0d43" from="equip" sha="4ba6f0bb" -->
  <!--@exalt Object id="MotMG 2024 Bow Glory Projectiles" type="0xECF" from="equip" sha="749ff29c" -->
  <!--@exalt Object id="MotMG 2024 Bow Insight Projectiles" type="0xED0" from="equip" sha="3c8d3f9e" -->
  <!--@exalt Object id="MotMG 2024 Sword Glory Projectiles" type="0xED1" from="equip" sha="03765117" -->
  <!--@exalt Object id="MotMG 2024 Sword Insight Projectiles" type="0xED2" from="equip" sha="f06662da" -->
  <!--@exalt Object id="MotMG 2024 Wand Glory Projectiles" type="0xED3" from="equip" sha="339d1f71" -->
  <!--@exalt Object id="MotMG 2024 Wand Insight Projectiles" type="0xED4" from="equip" sha="ab0abfbe" -->
  <!--@exalt Object id="MotMG 2024 Dagger Glory Projectiles" type="0xED5" from="equip" sha="e6672440" -->
  <!--@exalt Object id="MotMG 2024 Dagger Insight Projectiles" type="0xED6" from="equip" sha="3210d9ae" -->
  <!--@exalt Object id="MotMG 2024 Staff Glory Projectiles" type="0xED7" from="equip" sha="461be7da" -->
  <!--@exalt Object id="MotMG 2024 Staff Insight Projectiles" type="0xED8" from="equip" sha="6d4d92f2" -->
  <!--@exalt Object id="MotMG 2024 Katana Glory Projectiles" type="0xED9" from="equip" sha="b64bcac0" -->
  <!--@exalt Object id="MotMG 2024 Katana Insight Projectiles" type="0xEDA" from="equip" sha="1b315f66" -->
  <!--@exalt Object id="Shield of Jawgmur" type="0xEEC" from="equip" sha="a66a3119" -->
  <!--@exalt Object id="Kagebooshi" type="0xEED" from="equip" sha="276e4f5a" -->
  <!--@exalt Object id="Cavalry Lance 2" type="0xF0B" from="equip" sha="224746b9" -->
  <!--@exalt Object id="SamuraiST1" type="0xf3c" from="equip" sha="e728b53f" -->
  <!--@exalt Object id="Snake Charmer Pungi Shiny" type="0xF49" from="equip" sha="bfbb5767" -->
  <!--@exalt Object id="Vanguard's Visage Shiny" type="0xF4C" from="equip" sha="9270acf2" -->
  <!--@exalt Object id="Prism of Dancing Swords Shiny" type="0xF55" from="equip" sha="a2655f1a" -->
  <!--@exalt Object id="Peacekeeper Shiny" type="0xF59" from="equip" sha="65cfb729" -->
  <!--@exalt Object id="Kogbold Multitool Shiny" type="0xF91" from="equip" sha="17031112" -->
  <!--@exalt Object id="Kogbold Multitool Strike Proj Shiny" type="0xF92" from="equip" sha="4bf76a2a" -->
  <!--@exalt Object id="Kogbold Multitool Sweep Proj Shiny" type="0xF93" from="equip" sha="e8243657" -->
  <!--@exalt Object id="Ocular Entrapment Shiny" type="0xF95" from="equip" sha="ddfc22da" -->
  <!--@exalt Object id="Sphere of Ice" type="0x10CE" from="snowballRollingObjects" sha="f7977465" -->
  <!--@exalt Object id="EH Yellow Quiver" type="0x10ed" from="equip" sha="a85ce303" -->
  <!--@exalt Object id="EH Blue Quiver" type="0x10f2" from="equip" sha="e84f5eed" -->
  <!--@exalt Object id="EH Red Quiver" type="0x10f3" from="equip" sha="558465a7" -->
  <!--@exalt Object id="Spriteful Shield" type="0x13ab" from="equip" sha="e95e2114" -->
  <!--@exalt Object id="Freezing Quiver" type="0x1413" from="equip" sha="5e170c83" -->
  <!--@exalt Object id="Spiteful Scutum Shiny" type="0x1414" from="equip" sha="dce78822" -->
  <!--@exalt Object id="Murky Toxin Shiny" type="0x1415" from="equip" sha="92e7f747" -->
  <!--@exalt Object id="Shattered Heart Proc 1" type="0x1424" from="equip" sha="8a08f795" -->
  <!--@exalt Object id="Shattered Heart Proc 2" type="0x1425" from="equip" sha="ba58c80a" -->
  <!--@exalt Object id="Shattered Heart Proc 3" type="0x1426" from="equip" sha="aeca4b05" -->
  <!--@exalt Object id="Shattered Heart Proc 4" type="0x1427" from="equip" sha="1d16fbe8" -->
  <!--@exalt Object id="Shattered Heart Proc 5" type="0x1428" from="equip" sha="36efee5a" -->
  <!--@exalt Object id="Shattered Heart Proc 6" type="0x1429" from="equip" sha="84c6a51b" -->
  <!--@exalt Object id="Shattered Heart Proc 7" type="0x142A" from="equip" sha="236fd6b4" -->
  <!--@exalt Object id="Shattered Heart Proc 8" type="0x142B" from="equip" sha="f0c9d477" -->
  <!--@exalt Object id="Esben's Shattered Heart" type="0x142C" from="equip" sha="f190215c" -->
  <!--@exalt Object id="Maw of Malignance" type="0x1440" from="equip" sha="c5390f41" -->
  <!--@exalt Object id="Bubblegum Bucket" type="0x1443" from="equip" sha="280ca099" -->
  <!--@exalt Object id="S.H.E.A.T.H." type="0x1445" from="equip" sha="8a3b1087" -->
  <!--@exalt Object id="S.H.E.A.T.H. Proc Attack" type="0x1449" from="equipSubs" sha="921839eb" -->
  <!--@exalt Object id="Vision of Draconis" type="0x144A" from="equip" sha="d2b5bac8" -->
  <!--@exalt Object id="Ase's Echo" type="0x1492" from="equip" sha="2270da26" -->
  <!--@exalt Object id="Cocoon Quiver Shiny" type="0x149a" from="equip" sha="59783ffd" -->
  <!--@exalt Object id="Labyrinth Dweller's Sheath Shiny" type="0x149b" from="equip" sha="984040ed" -->
  <!--@exalt Object id="Esben's Shattered Heart Shiny" type="0x149c" from="equip" sha="81f81287" -->
  <!--@exalt Object id="Vision of Draconis Shiny" type="0x149d" from="equip" sha="33f747ed" -->
  <!--@exalt Object id="Noble Mandolin Shiny" type="0x149e" from="equip" sha="1ec0e031" -->
  <!--@exalt Object id="Shattered Heart Proc 1 Shiny" type="0x149f" from="equip" sha="9fb2b72b" -->
  <!--@exalt Object id="Shattered Heart Proc 2 Shiny" type="0x14A0" from="equip" sha="1aadf8e6" -->
  <!--@exalt Object id="Shattered Heart Proc 3 Shiny" type="0x14A1" from="equip" sha="dcc40ae9" -->
  <!--@exalt Object id="Shattered Heart Proc 4 Shiny" type="0x14A2" from="equip" sha="506accf3" -->
  <!--@exalt Object id="Shattered Heart Proc 5 Shiny" type="0x14A3" from="equip" sha="85836f80" -->
  <!--@exalt Object id="Shattered Heart Proc 6 Shiny" type="0x14A4" from="equip" sha="5d40c33d" -->
  <!--@exalt Object id="Shattered Heart Proc 7 Shiny" type="0x14A5" from="equip" sha="692a4685" -->
  <!--@exalt Object id="Shattered Heart Proc 8 Shiny" type="0x14A6" from="equip" sha="bd304ea6" -->
  <!--@exalt Object id="HoneyScepter Shiny" type="0x14AF" from="equip" sha="d247a1a1" -->
  <!--@exalt Object id="Cracked Crystal Skull Shiny" type="0x14B0" from="equip" sha="0cacc81a" -->
  <!--@exalt Object id="Marble Seal Shiny" type="0x14B1" from="equip" sha="fc0f6713" -->
  <!--@exalt Object id="Marionette Ravager Proc Shiny" type="0x14B9" from="equip" sha="3ff1a7b3" -->
  <Object type="0x14C0" id="Bottled Medusozoan Shiny">
      <DisplayId>Bottled Medusozoan</DisplayId>
      <InventoryAnimation />
      <Class>Equipment</Class>
      <Item />
      <SlotType>18</SlotType>
      <Usable />
      <Texture>
        <File>lofiObjShiny</File>
        <Index>413</Index>
      </Texture>
      <Description>A youthful jellyfish taken from the reefs of the ocean realms, residing within a coralglass jar.</Description>
      <ExtraTooltipData>
        <EffectInfo name="Effect" description="Tosses a friendly cnidarian" />
        <EffectInfo name="Poison" description="2500 damage over 3 seconds within 3.5-4.5 squares" />
        <EffectInfo name="" description="1.5 seconds to throw" />
      </ExtraTooltipData>
      <Activate objectId="CR Friendly Cnidarian Shiny" color="0xFFA447">ObjectToss</Activate>
      <MpCost>100</MpCost>
      <ActivateOnEquip stat="DEX" amount="4">IncrementStat</ActivateOnEquip>
      <ActivateOnEquip stat="DEF" amount="2">IncrementStat</ActivateOnEquip>
      <BagType>6</BagType>
      <Soulbound />
      <XPBonus>7</XPBonus>
      <Labels>EQUIPMENT,ABILITY,POISON,UT,TAB_UT,POWERTIER_A,XPBONUS,MPCOST,ORG_REEF,SHINY</Labels>
      </Object>
  <!--@exalt Object id="S.H.E.A.T.H. S.H.I.N.Y." type="0x14C9" from="equip" sha="42808687" -->
  <!--@exalt Object id="pD Tome Shiny" type="0x14CA" from="equip" sha="10958b00" -->
  <!--@exalt Object id="Ase's Echo Shiny" type="0x14CD" from="equip" sha="6f3b5b33" -->
  <!--@exalt Object id="Pandemic Poison Shiny" type="0x14D7" from="equip" sha="70a1b232" -->
  <!--@exalt Object id="EH Yellow Quiver Shiny" type="0x14DF" from="equip" sha="3beaa072" -->
  <!--@exalt Object id="EH Red Quiver Shiny" type="0x14E0" from="equip" sha="88d0bf99" -->
  <!--@exalt Object id="EH Blue Quiver Shiny" type="0x14E1" from="equip" sha="0c4a76a6" -->
  <!--@exalt Object id="EH Green Quiver Shiny" type="0x14E2" from="equip" sha="570035c1" -->
  <!--@exalt Object id="Cave Dweller Trap Shiny" type="0x14E4" from="equip" sha="7b7625ce" -->
  <!--@exalt Object id="ChainScytheProcD Shiny" type="0x14EA" from="equip" sha="276e6f87" -->
  <!--@exalt Object id="Wandering Souls Spell Shiny" type="0x14EC" from="equip" sha="08846ebb" -->
  <!--@exalt Object id="3RogueST1" type="0x14EF" from="equip" sha="9a26dd4b" -->
  <!--@exalt Object id="Mace of the Depths Shiny" type="0x15C7" from="equip" sha="dd827e80" -->
  <!--@exalt Object id="Orb of Aether Shiny" type="0x15C9" from="equip" sha="dc3b19bc" -->
  <!--@exalt Object id="tD Cloak Shiny" type="0x15CC" from="equip" sha="828e8153" -->
  <!--@exalt Object id="Carboniferous Tome Proc 1 Shiny" type="0x166F" from="equip" sha="55f55552" -->
  <!--@exalt Object id="Carboniferous Tome Proc 2 Shiny" type="0x1670" from="equip" sha="ecefd6a2" -->
  <!--@exalt Object id="Carboniferous Tome Proc 3 Shiny" type="0x1671" from="equip" sha="7b48b763" -->
  <!--@exalt Object id="Deep Sea Abyss Cloak Proc 1 Shiny" type="0x1672" from="equip" sha="9d314b3a" -->
  <!--@exalt Object id="Deep Sea Abyss Cloak Proc 2 Shiny" type="0x1673" from="equip" sha="93815842" -->
  <!--@exalt Object id="Overwhelming Axehead Shiny" type="0x1674" from="equip" sha="44098dbb" -->
  <!--@exalt Object id="Draconic Insignia Shiny" type="0x1675" from="equip" sha="2667dc7d" -->
  <!--@exalt Object id="Irradiance Sheath Shiny" type="0x1676" from="equip" sha="4ac9c28f" -->
  <Object type="0x16A3" id="Sandstone Seal Shiny">
      <DisplayId>Sandstone Seal</DisplayId>
      <InventoryAnimation />
      <Class>Equipment</Class>
      <Item />
      <Texture>
        <File>lofiObjShiny</File>
        <Index>511</Index>
      </Texture>
      <SlotType>12</SlotType>
      <Description>Created to guide the spirits of the desert, this seal has infused itself with their energy over many years. This spiritual energy affects living creatures in unconventional ways compared to normal practices.</Description>
      <Sound>spell/light_heal</Sound>
      <Usable />
      <Activate amount="15" duration="5" noStack="false" range="5" stat="VIT" channel="diminishingReturns">StatBoostAura</Activate>
      <Activate effect="Damaging" color="0x90C2E7" duration="5" range="5" scalingStat="WIS" statModScalingMin="50" statModDuration="0.1" statModRadius="0.1">ConditionEffectAura</Activate>
      <ActivateOnEquip amount="40" stat="MAXHP">IncrementStat</ActivateOnEquip>
      <ActivateOnEquip amount="3" stat="DEX">IncrementStat</ActivateOnEquip>
      <MpCost>70</MpCost>
      <BagType>4</BagType>
      <XPBonus>5</XPBonus>
      <Soulbound />
      <Labels>EQUIPMENT,ABILITY,SEAL,UT,TAB_UT,POWERTIER_D,TRADEABLE,XPBONUS,MPCOST,ORG_RUINS,SHINY,STATMOD</Labels>
      </Object>
  <!--@exalt Object id="Tipsy Topper Shiny" type="0x16A4" from="equip" sha="950298e2" -->
  <!--@exalt Object id="Igneous Starblossom Shiny" type="0x16A6" from="equip" sha="b6ca2276" -->
  <!--@exalt Object id="Tome of Frigid Protection" type="0x16de" from="equip" sha="d1a5936a" -->
  <!--@exalt Object id="Helm of the Jack-o'-naut" type="0x1794" from="equip" sha="f3b50751" -->
  <!--@exalt Object id="Kageboshi" type="0x183d" from="equip" sha="edd3f7e5" -->
  <!--@exalt Object id="Sakura Wakizashi" type="0x183e" from="equip" sha="3d05ae4d" -->
  <!--@exalt Object id="2HuntressST1" type="0x1845" from="equip" sha="7e0cc06d" -->
  <!--@exalt Object id="Kageboshi Shiny" type="0x1A05" from="equip" sha="2f28165a" -->
  <!--@exalt Object id="The Triangle Shiny" type="0x1A0C" from="equip" sha="697babd9" -->
  <!--@exalt Object id="Simple Wakizashi" type="0x1aaa" from="equip" sha="c174c52b" -->
  <!--@exalt Object id="Steel Wakizashi" type="0x1aab" from="equip" sha="4e52baab" -->
  <!--@exalt Object id="Crimson Wakizashi" type="0x1aac" from="equip" sha="02650227" -->
  <!--@exalt Object id="Enforced Wakizashi" type="0x1aad" from="equip" sha="13059e15" -->
  <!--@exalt Object id="Turquoise Wakizashi" type="0x1aae" from="equip" sha="2f0262cd" -->
  <!--@exalt Object id="Jade-Imbued Wakizashi" type="0x1aaf" from="equip" sha="63fbeedb" -->
  <!--@exalt Object id="Royal Wakizashi" type="0x1ab0" from="equip" sha="b59a9d1e" -->
  <!--@exalt Object id="AoOPoison" type="0x1b19" from="equip" sha="bc5700cb" -->
  <!--@exalt Object id="AoOHelm" type="0x1b1a" from="equip" sha="268b00ad" -->
  <!--@exalt Object id="AoO Shield Proc" type="0x1b1b" from="equip" sha="22b211dc" -->
  <!--@exalt Object id="Mace of the Celestial Forest Shiny" type="0x1C75" from="equip" sha="9e822b45" -->
  <!--@exalt Object id="Cloak of Bloody Surprises Shiny" type="0x1C80" from="equip" sha="1c236b5b" -->
  <!--@exalt Object id="Ronin's Wakizashi Shiny" type="0x1C89" from="equip" sha="806233c3" -->
  <!--@exalt Object id="Quiver of Thunder Shiny" type="0x1C8D" from="equip" sha="c03be764" -->
  <!--@exalt Object id="3VNecroST1" type="0x1CA2" from="equip" sha="607dd959" -->
  <!--@exalt Object id="Ever Green Skull" type="0x1CBB" from="equip" sha="b037370d" -->
  <!--@exalt Object id="Tome of Forbidden Knowledge Shiny" type="0x1CCF" from="equip" sha="ffa6bf1b" -->
  <!--@exalt Object id="Sealed Crystal Skull Shiny" type="0x1CD2" from="equip" sha="cfcac4c2" -->
  <!--@exalt Object id="Orb of Conflict Shiny" type="0x1CD4" from="equip" sha="b47d64c5" -->
  <!--@exalt Object id="Wand of Hidden Knowledge Proc Shiny" type="0x1CE3" from="equip" sha="88c2d12d" -->
  <!--@exalt Object id="Adamantine Helm Shiny" type="0x1CE5" from="equip" sha="d7178457" -->
  <!--@exalt Object id="tD WakiProcA Shiny" type="0x1CE8" from="equip" sha="01f5d31d" -->
  <!--@exalt Object id="tD WakiProcB Shiny" type="0x1CEA" from="equip" sha="8d658241" -->
  <!--@exalt Object id="tD WakiProcC Shiny" type="0x1CEC" from="equip" sha="f7175a80" -->
  <!--@exalt Object id="tD Waki Shiny" type="0x1CED" from="equip" sha="f57a9adc" -->
  <!--@exalt Object id="Vitamine Buster Shiny" type="0x1CF2" from="equip" sha="323de98c" -->
  <!--@exalt Object id="Sulfuric Stone Shiny" type="0x1CF3" from="equip" sha="d7fee20e" -->
  <!--@exalt Object id="Minotaur Mace" type="0x1D09" from="equip" sha="f488e6dd" -->
  <!--@exalt Object id="Shield of Ogmur Shiny" type="0x1D25" from="equip" sha="df13420c" -->
  <!--@exalt Object id="Swarmlord's Sigil Shiny" type="0x1D27" from="equip" sha="5aa3d396" -->
  <!--@exalt Object id="Sharktooth Sigil Shiny" type="0x1D31" from="equip" sha="f317e275" -->
  <!--@exalt Object id="Maw of Malignance Shiny" type="0x1D32" from="equip" sha="170ff2ab" -->
  <!--@exalt Object id="Wakizashi of Crossing Fires Shiny" type="0x1D35" from="equip" sha="c41acf46" -->
  <!--@exalt Object id="Crystalline Sigil Shiny" type="0x1D4F" from="equip" sha="1579e86b" -->
  <!--@exalt Object id="Esben's Vows Shiny" type="0x1D52" from="equip" sha="6d33efaa" -->
  <!--@exalt Object id="Onhit Quiver Projectile T6" type="0x1d94" from="equip" sha="fa6f17ea" -->
  <!--@exalt Object id="Onhit Quiver Projectile T7" type="0x1d95" from="equip" sha="6c00f377" -->
  <!--@exalt Object id="Onhit Spell Projectile T6" type="0x1d96" from="equip" sha="d79b00ef" -->
  <!--@exalt Object id="Onhit Spell Projectile T7" type="0x1d97" from="equip" sha="1537944a" -->
  <!--@exalt Object id="Onhit Shield Projectile T6" type="0x1d98" from="equip" sha="f43f1168" -->
  <!--@exalt Object id="Onhit Shield Projectile T7" type="0x1d99" from="equip" sha="cfe172a6" -->
  <!--@exalt Object id="Onhit Star Projectile T6" type="0x1d9A" from="equip" sha="1df72aba" -->
  <!--@exalt Object id="Onhit Star Projectile T7" type="0x1d9B" from="equip" sha="794ce7e9" -->
  <!--@exalt Object id="Onhit Wakizashi Projectile T6" type="0x1d9C" from="equip" sha="a902911e" -->
  <!--@exalt Object id="Onhit Wakizashi Projectile T7" type="0x1d9D" from="equip" sha="bf0c6288" -->
  <!--@exalt Object id="Onhit Mace Projectile T6" type="0x1d9E" from="equip" sha="0b1ce02d" -->
  <!--@exalt Object id="Onhit Mace Projectile T7" type="0x1d9F" from="equip" sha="1db4e7f9" -->
  <!--@exalt Object id="ArcherST1" type="0x1e45" from="equip" sha="d0b5f067" -->
  <!--@exalt Object id="NinjaST1" type="0x1e58" from="equip" sha="a2963328" -->
  <!--@exalt Object id="2PriestST1" type="0x200d" from="equip" sha="77fb9eb2" -->
  <!--@exalt Object id="Burning Retribution Spell" type="0x2055" from="equip" sha="40b02618" -->
  <!--@exalt Object id="Tome of Hallowed Language" type="0x2056" from="equip" sha="9649edd8" -->
  <!--@exalt Object id="Quiver of the Autumn King" type="0x2057" from="equip" sha="9611d099" -->
  <!--@exalt Object id="Cloak of Nightmares" type="0x2058" from="equip" sha="82e552c6" -->
  <!--@exalt Object id="Helm of the Tribune" type="0x2059" from="equip" sha="c2cda122" -->
  <!--@exalt Object id="Shield of Orcish Regalia" type="0x205a" from="equip" sha="54742da8" -->
  <!--@exalt Object id="Seal of Invocation" type="0x205b" from="equip" sha="7a267f80" -->
  <!--@exalt Object id="Necrofish Poison" type="0x205c" from="equip" sha="a223e9d8" -->
  <!--@exalt Object id="Mindwaster Skull" type="0x205d" from="equip" sha="d33fc2d6" -->
  <!--@exalt Object id="Depthchaser Trap" type="0x205e" from="equip" sha="db359ed9" -->
  <!--@exalt Object id="Dimensiongate Orb" type="0x205f" from="equip" sha="f874bbae" -->
  <!--@exalt Object id="Prism of Reveries" type="0x2060" from="equip" sha="e9a6ce07" -->
  <!--@exalt Object id="Scepter of the Firmament" type="0x2061" from="equip" sha="942baac7" -->
  <!--@exalt Object id="Dynastic Star" type="0x2062" from="equip" sha="61d0362c" -->
  <!--@exalt Object id="Virtuous Wakizashi" type="0x2063" from="equip" sha="c5fcc724" -->
  <!--@exalt Object id="Cloak of Winter" type="0x208d" from="equip" sha="2d8b734e" -->
  <!--@exalt Object id="Snowbound Orb" type="0x208e" from="equip" sha="4e126e6a" -->
  <!--@exalt Object id="Pathfinder's Helm" type="0x208f" from="equip" sha="fe50b169" -->
  <!--@exalt Object id="Coalbearing Quiver" type="0x2090" from="equip" sha="6deb8568" -->
  <!--@exalt Object id="Skull of Krampus" type="0x2091" from="equip" sha="2a8eaabf" -->
  <!--@exalt Object id="Vigil Spell" type="0x2092" from="equip" sha="3d746aa3" -->
  <!--@exalt Object id="Greedsnatcher Trap" type="0x2093" from="equip" sha="bcf553b1" -->
  <!--@exalt Object id="Resounding Shield" type="0x2094" from="equip" sha="b66c22b8" -->
  <!--@exalt Object id="Ornamental Prism" type="0x2095" from="equip" sha="85fcb4ec" -->
  <!--@exalt Object id="Nativity Tome" type="0x2096" from="equip" sha="f2dcc5a3" -->
  <!--@exalt Object id="Holly Poison" type="0x2097" from="equip" sha="957b36bd" -->
  <!--@exalt Object id="Advent Seal" type="0x2098" from="equip" sha="3f1d464e" -->
  <!--@exalt Object id="Ilex Star" type="0x2099" from="equip" sha="60b9808e" -->
  <!--@exalt Object id="Scepter of Sainthood" type="0x209a" from="equip" sha="9421f512" -->
  <!--@exalt Object id="Orb of Aether" type="0x20c2" from="equip" sha="3a0c0f59" -->
  <!--@exalt Object id="Legacy Ghastly Drape" type="0x21a2" from="equip" sha="73a471e1" -->
  <!--@exalt Object id="Legacy Ancient Spell: Pierce" type="0x21a9" from="equip" sha="ec2cb060" -->
  <!--@exalt Object id="2WarriorST1" type="0x21da" from="equip" sha="0cc4d407" -->
  <!--@exalt Object id="Cannon Cluster Proc" type="0x21e0" from="equip" sha="280ad2e7" -->
  <!--@exalt Object id="WizardST1" type="0x21f4" from="equip" sha="ece0abd2" -->
  <!--@exalt Object id="3NecroST1" type="0x2251" from="equip" sha="0f972036" -->
  <!--@exalt Object id="3AssassinST1" type="0x2255" from="equip" sha="32ef5d3f" -->
  <!--@exalt Object id="Thousand Suns Spell" type="0x229e" from="equip" sha="3d0198b3" -->
  <!--@exalt Object id="Wakizashi of Eastern Winds" type="0x2322" from="equip" sha="c55237e1" -->
  <!--@exalt Object id="Onyx Shield of the Mad God" type="0x2339" from="equip" sha="a4391d41" -->
  <!--@exalt Object id="PriestST1" type="0x235E" from="equip" sha="37e75b80" -->
  <!--@exalt Object id="MysticST1" type="0x2362" from="equip" sha="e6cd106c" -->
  <!--@exalt Object id="Legacy Seal of the Enchanted Forest" type="0x2366" from="equip" sha="3166dca3" -->
  <!--@exalt Object id="Cocoon Quiver" type="0x2381" from="equip" sha="14699453" -->
  <!--@exalt Object id="Wakizashi of Crossing Fires" type="0x23c0" from="equip" sha="0ab49891" -->
  <Object type="0x25bc" id="Sandstone Seal">
      <Class>Equipment</Class>
      <Item />
      <Texture>
        <File>ancientRuinsObjects8x8</File>
        <Index>0x02</Index>
      </Texture>
      <SlotType>12</SlotType>
      <Description>Created to guide the spirits of the desert, this seal has infused itself with their energy over many years. This spiritual energy affects living creatures in unconventional ways compared to normal practices.</Description>
      <Sound>spell/light_heal</Sound>
      <Usable />
      <Activate amount="15" duration="5" noStack="false" range="5" stat="VIT" channel="diminishingReturns">StatBoostAura</Activate>
      <Activate effect="Damaging" color="0xff0080" duration="5" range="5" scalingStat="WIS" statModScalingMin="50" statModDuration="0.1" statModRadius="0.1">ConditionEffectAura</Activate>
      <ActivateOnEquip amount="40" stat="MAXHP">IncrementStat</ActivateOnEquip>
      <ActivateOnEquip amount="3" stat="DEX">IncrementStat</ActivateOnEquip>
      <MpCost>70</MpCost>
      <BagType>4</BagType>
      <XPBonus>5</XPBonus>
      <Labels>EQUIPMENT,ABILITY,SEAL,UT,TAB_UT,POWERTIER_D,TRADEABLE,XPBONUS,MPCOST,ORG_RUINS,STATMOD</Labels>
      </Object>
  <!--@exalt Object id="Amber Encrusted Helmet" type="0x25bd" from="equip" sha="337915d5" -->
  <!--@exalt Object id="RogueST1" type="0x2751" from="equip" sha="00aa0712" -->
  <!--@exalt Object id="Mace of the Celestial Forest" type="0x2833" from="equip" sha="6c2ad823" -->
  <!--@exalt Object id="Hivemind Mace" type="0x283f" from="equip" sha="3a9cb540" -->
  <!--@exalt Object id="Incubation Mace" type="0x2840" from="equip" sha="d30d55ba" -->
  <!--@exalt Object id="Eye of the Spider Enchantment Proc" type="0x2F72" from="equipSubs" sha="32601ee5" -->
  <!--@exalt Object id="Oryxmas Carol" type="0x2f87" from="equip" sha="d6dde993" -->
  <!--@exalt Object id="Marionette Ravager Proc" type="0x363f" from="equip" sha="3684564a" -->
  <!--@exalt Object id="Sealed Crystal Skull" type="0x36a3" from="equip" sha="6a4da085" -->
  <!--@exalt Object id="Penetrating Blast Spell" type="0x36a4" from="equip" sha="87bca2d6" -->
  <!--@exalt Object id="Spider Shuriken" type="0x3745" from="equip" sha="007baf23" -->
  <!--@exalt Object id="Lullaby" type="0x377f" from="equip" sha="b242f575" -->
  <!--@exalt Object id="Enhanced Morning Shot 3" type="0x3780" from="equip" sha="8a37c568" -->
  <!--@exalt Object id="Enhanced Spellblade Shot 1" type="0x3781" from="equip" sha="42bf0fa3" -->
  <!--@exalt Object id="Mace of the Depths" type="0x3784" from="equip" sha="880df373" -->
  <!--@exalt Object id="2SummonerST1" type="0x378b" from="equip" sha="92d9cfae" -->
  <!--@exalt Object id="SummonerST1" type="0x3793" from="equip" sha="b7c81820" -->
  <!--@exalt Object id="AoOMace" type="0x37a5" from="equip" sha="a3bec7fd" -->
  <!--@exalt Object id="Scepter of MotMG" type="0x37b9" from="equip" sha="0ddb6abb" -->
  <!--@exalt Object id="Poison of MotMG" type="0x37cb" from="equip" sha="1aba6bc4" -->
  <!--@exalt Object id="Crystal Mace" type="0x3800" from="equip" sha="fc41cd10" -->
  <!--@exalt Object id="Mace of the North Pole" type="0x3805" from="equip" sha="dd68a4cf" -->
  <!--@exalt Object id="2BardST1" type="0x3812" from="equip" sha="1737e4f8" -->
  <!--@exalt Object id="2KenseiST1" type="0x382c" from="equip" sha="5b7f9bb9" -->
  <!--@exalt Object id="2KenseiST2A" type="0x382f" from="equip" sha="f443bdf9" -->
  <!--@exalt Object id="2KenseiST2B" type="0x3830" from="equip" sha="d5322963" -->
  <!--@exalt Object id="2KenseiST2E" type="0x3833" from="equip" sha="79334da5" -->
  <!--@exalt Object id="2KenseiST2F" type="0x3834" from="equip" sha="7ab995d5" -->
  <!--@exalt Object id="2KenseiST2G" type="0x3835" from="equip" sha="cb2ac67c" -->
  <!--@exalt Object id="2KenseiST2J" type="0x3838" from="equip" sha="6ee309c9" -->
  <!--@exalt Object id="2KenseiST2K" type="0x3839" from="equip" sha="8414ceaa" -->
  <!--@exalt Object id="2KenseiST2L" type="0x383a" from="equip" sha="8dceccdc" -->
  <!--@exalt Object id="Summoning Mace" type="0x3843" from="equip" sha="029ca8b3" -->
  <!--@exalt Object id="Ritual Mace" type="0x3844" from="equip" sha="3eed1f99" -->
  <!--@exalt Object id="Disciple Mace" type="0x3845" from="equip" sha="c6610a91" -->
  <!--@exalt Object id="Specialist Mace" type="0x3846" from="equip" sha="4cc58379" -->
  <!--@exalt Object id="Adept Mace" type="0x3847" from="equip" sha="c9a8aa04" -->
  <!--@exalt Object id="Monarch Mace" type="0x3848" from="equip" sha="8b96a6db" -->
  <!--@exalt Object id="Sovereign Mace" type="0x3849" from="equip" sha="59b97aa1" -->
  <!--@exalt Object id="Grandmaster Mace" type="0x384a" from="equip" sha="00b4d29d" -->
  <!--@exalt Object id="Overlord Mace" type="0x384b" from="equip" sha="52c9a420" -->
  <!--@exalt Object id="Enhanced Flail Ball 3" type="0x385e" from="equip" sha="c1ccee82" -->
  <!--@exalt Object id="Enhanced Magic Shot 2" type="0x386a" from="equip" sha="07d35d9b" -->
  <!--@exalt Object id="Enhanced Magic Shot 3" type="0x386b" from="equip" sha="c261ed0e" -->
  <!--@exalt Object id="Enhanced Bow Shot 2" type="0x386c" from="equip" sha="bfa545b6" -->
  <!--@exalt Object id="Enhanced Bow Shot 3" type="0x386d" from="equip" sha="3d804dc7" -->
  <!--@exalt Object id="Enhanced Bow Shot 1" type="0x386f" from="equip" sha="faf3862d" -->
  <!--@exalt Object id="Enhanced Flail Ball 2" type="0x3876" from="equip" sha="ac03d35d" -->
  <!--@exalt Object id="Enhanced Flail Ball 1" type="0x3877" from="equip" sha="9b6c2587" -->
  <!--@exalt Object id="Enhanced Tachi Shot 1" type="0x387b" from="equip" sha="28941b8d" -->
  <!--@exalt Object id="Enhanced Tachi Shot 2" type="0x387c" from="equip" sha="07b08f13" -->
  <!--@exalt Object id="Enhanced Tachi Shot 3" type="0x387d" from="equip" sha="6e9a226e" -->
  <!--@exalt Object id="Enhanced Dagger Shot 1" type="0x387e" from="equip" sha="ed09da99" -->
  <!--@exalt Object id="Enhanced Dagger Shot 2" type="0x387f" from="equip" sha="f4ba8039" -->
  <!--@exalt Object id="Enhanced Dagger Shot 3" type="0x3883" from="equip" sha="6e6897a2" -->
  <!--@exalt Object id="Enhanced Morning Shot 1" type="0x3884" from="equip" sha="1330f378" -->
  <!--@exalt Object id="Enhanced Morning Shot 2" type="0x3885" from="equip" sha="999dcf65" -->
  <!--@exalt Object id="Slashing Sheath" type="0x3910" from="equip" sha="c50ecaf6" -->
  <!--@exalt Object id="Timber Sheath" type="0x3911" from="equip" sha="07dd52d3" -->
  <!--@exalt Object id="Vineland Sheath" type="0x3912" from="equip" sha="5c1c4b2d" -->
  <!--@exalt Object id="Haze Sheath" type="0x3913" from="equip" sha="8be7634f" -->
  <!--@exalt Object id="Ichor Sheath" type="0x3914" from="equip" sha="b281bb7c" -->
  <!--@exalt Object id="Serpentine Sheath" type="0x3915" from="equip" sha="544fdec3" -->
  <!--@exalt Object id="Great Shinobi Sheath" type="0x3916" from="equip" sha="fb4ac58f" -->
  <!--@exalt Object id="Sonic Wave Sheath" type="0x3917" from="equip" sha="c5e52c30" -->
  <!--@exalt Object id="Asura Sheath" type="0x3918" from="equip" sha="a2cbf8ab" -->
  <!--@exalt Object id="AoOSheath" type="0x3944" from="equip" sha="d80fc55d" -->
  <!--@exalt Object id="Paper Machete" type="0x3945" from="equip" sha="d168a801" -->
  <!--@exalt Object id="Snowman's Sheath" type="0x3946" from="equip" sha="584c81ac" -->
  <!--@exalt Object id="Spirit's Bane" type="0x396a" from="equip" sha="44f70696" -->
  <!--@exalt Object id="Moon Rage Proc" type="0x39b4" from="equip" sha="68e514f5" -->
  <!--@exalt Object id="HWarriorST1" type="0x39b6" from="equip" sha="69d63a4a" -->
  <!--@exalt Object id="HSummonerST1" type="0x39bc" from="equip" sha="3cb18e37" -->
  <!--@exalt Object id="HPriestST1" type="0x39c1" from="equip" sha="5ed42c76" -->
  <!--@exalt Object id="HHuntressST1" type="0x39c6" from="equip" sha="afac5254" -->
  <!--@exalt Object id="Cloak of Eerie Trepidation" type="0x39df" from="equip" sha="3cfe9258" -->
  <!--@exalt Object id="Irradiance Sheath" type="0x39e0" from="equip" sha="65523896" -->
  <!--@exalt Object id="Kaiken" type="0x39e1" from="equip" sha="8af6492e" -->
  <!--@exalt Object id="Volcanic Sheath" type="0x39e2" from="equip" sha="e9f493c2" -->
  <!--@exalt Object id="Labyrinth Dweller's Sheath" type="0x39e3" from="equip" sha="0f09da53" -->
  <!--@exalt Object id="Quartermaster Scabbard" type="0x39e4" from="equip" sha="30ac0d56" -->
  <!--@exalt Object id="KenseiST1" type="0x3a13" from="equip" sha="0fadd2f1" -->
  <!--@exalt Object id="Adamantine Helm" type="0x3a1b" from="equip" sha="8eda0b5b" -->
  <!--@exalt Object id="Peacekeeper (Rehearsal)" type="0x3a30" from="equip" sha="f3321fed" -->
  <!--@exalt Object id="Vanguard's Visage (Rehearsal)" type="0x3a31" from="equip" sha="63ba9c39" -->
  <!--@exalt Object id="Noble Mandolin (Rehearsal)" type="0x3a33" from="equip" sha="6875c739" -->
  <!--@exalt Object id="Polarity Poison (Rehearsal)" type="0x3a34" from="equip" sha="c7f4b159" -->
  <!--@exalt Object id="Sentinel's Sidearm (Rehearsal)" type="0x3a35" from="equip" sha="323e16a9" -->
  <!--@exalt Object id="Primal Arcana (Rehearsal)" type="0x3a36" from="equip" sha="cc8fe705" -->
  <!--@exalt Object id="Primal Arcana Proc (Rehearsal)" type="0x3a37" from="equip" sha="3b938d3d" -->
  <!--@exalt Object id="Peacekeeper" type="0x3a80" from="equip" sha="471e51c6" -->
  <!--@exalt Object id="Vanguard's Visage" type="0x3a84" from="equip" sha="2e98ee4c" -->
  <!--@exalt Object id="Noble Mandolin" type="0x3a85" from="equip" sha="c19c362c" -->
  <!--@exalt Object id="Primal Arcana" type="0x3a90" from="equip" sha="78dde725" -->
  <!--@exalt Object id="Mighty Stein" type="0x3d66" from="equip" sha="d76f196b" -->
  <!--@exalt Object id="HTT Quiver Proc 1" type="0x3d89" from="equip" sha="36f5f788" -->
  <!--@exalt Object id="HTT Quiver Proc 2" type="0x3d8a" from="equip" sha="eb32201f" -->
  <!--@exalt Object id="HTT Quiver Proc 3" type="0x3d8b" from="equip" sha="a03d0f00" -->
  <!--@exalt Object id="HTT Quiver Proc 4" type="0x3d8c" from="equip" sha="1172c878" -->
  <!--@exalt Object id="Q.U.I.V.E.R." type="0x3d91" from="equip" sha="cbffd024" -->
  <!--@exalt Object id="2ArcherST1C" type="0x4216" from="equip" sha="955f58e5" -->
  <!--@exalt Object id="2ArcherST1D" type="0x4217" from="equip" sha="32ed2cdf" -->
  <!--@exalt Object id="2ArcherST1E" type="0x4218" from="equip" sha="be4e44e9" -->
  <!--@exalt Object id="2NecroST1" type="0x4252" from="equip" sha="58cdf77b" -->
  <!--@exalt Object id="2NecroST2ProcA" type="0x4256" from="equip" sha="54727d6c" -->
  <!--@exalt Object id="2NecroST2ProcB" type="0x4257" from="equip" sha="050d6e87" -->
  <!--@exalt Object id="Esben's Vows" type="0x4291" from="equip" sha="83dd84d7" -->
  <!--@exalt Object id="2TricksterST1" type="0x42ef" from="equip" sha="d7a5ee2d" -->
  <!--@exalt Object id="Sentinel's Sidearm" type="0x4323" from="equip" sha="d1767aae" -->
  <!--@exalt Object id="2PaladinST1" type="0x43ec" from="equip" sha="af5c632b" -->
  <!--@exalt Object id="EH Green Quiver" type="0x449c" from="equip" sha="82447c16" -->
  <!--@exalt Object id="Tome of Holy Protection Shiny" type="0x4536" from="equip" sha="b9d78e1a" -->
  <!--@exalt Object id="pD Scepter Shiny" type="0x4537" from="equip" sha="8d7a1c05" -->
  <!--@exalt Object id="Penetrating Blast Spell Shiny" type="0x4538" from="equip" sha="182c6c88" -->
  <!--@exalt Object id="Plague Poison Shiny" type="0x45b5" from="equip" sha="e3b1b4eb" -->
  <!--@exalt Object id="Deadly Keg" type="0x45b7" from="equip" sha="1c520a92" -->
  <!--@exalt Object id="Tipsy Topper" type="0x45b8" from="equip" sha="0960fd5d" -->
  <!--@exalt Object id="Double Vision Darts" type="0x45b9" from="equip" sha="99695a03" -->
  <!--@exalt Object id="ChainScytheProcA" type="0x45cf" from="equip" sha="23a867f2" -->
  <!--@exalt Object id="ChainScytheProcB" type="0x45d0" from="equip" sha="719e5811" -->
  <!--@exalt Object id="ChainScytheProcC" type="0x45d1" from="equip" sha="64f1414c" -->
  <!--@exalt Object id="ChainScytheProcD" type="0x45d2" from="equip" sha="ee346c46" -->
  <!--@exalt Object id="ChainScytheProcE" type="0x45d3" from="equip" sha="b3fa1437" -->
  <!--@exalt Object id="2RogueST1" type="0x45d9" from="equip" sha="34a2619d" -->
  <!--@exalt Object id="Spider Shuriken Shiny" type="0x460d" from="equip" sha="61fc99d7" -->
  <!--@exalt Object id="Cloak of the Mad God Shiny" type="0x460e" from="equip" sha="7b1d2611" -->
  <!--@exalt Object id="Cnidaria Rod Shiny" type="0x460f" from="equip" sha="65d66097" -->
  <!--@exalt Object id="Polarity Poison Shiny" type="0x4610" from="equip" sha="1e9a1335" -->
  <!--@exalt Object id="Ghostly Concealmeant Proc" type="0x4612" from="equip" sha="aa576c66" -->
  <!--@exalt Object id="Nightmares Proc" type="0x4614" from="equip" sha="526fb27a" -->
  <!--@exalt Object id="Shadows Proc" type="0x4617" from="equip" sha="6566be99" -->
  <!--@exalt Object id="Darkness Proc" type="0x4619" from="equip" sha="81d78c1a" -->
  <!--@exalt Object id="Speed Proc" type="0x461B" from="equip" sha="e72d879c" -->
  <!--@exalt Object id="Night Thief Proc" type="0x461D" from="equip" sha="11e8143b" -->
  <!--@exalt Object id="Red Agent Proc" type="0x461F" from="equip" sha="c8208e05" -->
  <!--@exalt Object id="Endless Twilight Proc" type="0x4621" from="equip" sha="36c29986" -->
  <!--@exalt Object id="Emptiness Proc" type="0x4623" from="equip" sha="596e05db" -->
  <!--@exalt Object id="Winter Proc" type="0x4624" from="equip" sha="1b19788c" -->
  <!--@exalt Object id="Ghastly Drape Proc" type="0x4625" from="equip" sha="3de824a6" -->
  <!--@exalt Object id="Mad God Proc" type="0x4628" from="equip" sha="bb8f8f9d" -->
  <!--@exalt Object id="tD Cloak Proc" type="0x462a" from="equip" sha="a0835a28" -->
  <!--@exalt Object id="Refraction Proc" type="0x462C" from="equip" sha="0821c147" -->
  <!--@exalt Object id="AoOCloak Proc" type="0x462E" from="equip" sha="fa462086" -->
  <!--@exalt Object id="Piper's Pan Flute" type="0x469a" from="equip" sha="9afff9f9" -->
  <!--@exalt Object id="Mouse Trap" type="0x469f" from="equip" sha="add4d839" -->
  <!--@exalt Object id="Polarity Poison" type="0x47ab" from="equip" sha="e93ada20" -->
  <!--@exalt Object id="apetizerPlate1" type="0x47b5" from="equip" sha="165ca46f" -->
  <!--@exalt Object id="Eggshell Cowl" type="0x47b6" from="equip" sha="a693a33d" -->
  <!--@exalt Object id="Recursion Mace" type="0x4843" from="equip" sha="16ad2b07" -->
  <!--@exalt Object id="Crystal Key Proc" type="0x4b33" from="equip" sha="7de05e79" -->
  <!--@exalt Object id="Mimicry Trap" type="0x4b34" from="equip" sha="85b1d5b3" -->
  <!--@exalt Object id="Prismimic" type="0x4b36" from="equip" sha="a1a20f12" -->
  <!--@exalt Object id="2AssassinST1" type="0x4b39" from="equip" sha="340ef8e9" -->
  <!--@exalt Object id="2NinjaST1" type="0x4b3e" from="equip" sha="3cd81f4c" -->
  <!--@exalt Object id="2MysticST1" type="0x4b44" from="equip" sha="3f3275b9" -->
  <!--@exalt Object id="Crystal Kunai Proc" type="0x4b47" from="equip" sha="12a5f534" -->
  <!--@exalt Object id="AoOSpell" type="0x4b52" from="equip" sha="10f3a6bf" -->
  <!--@exalt Object id="AoOStar" type="0x4b5b" from="equip" sha="bce80301" -->
  <!--@exalt Object id="AoOScepter" type="0x4b62" from="equip" sha="8ced1592" -->
  <!--@exalt Object id="tD Seal" type="0x4b68" from="equip" sha="59dd1cae" -->
  <!--@exalt Object id="tD Cloak" type="0x4b6b" from="equip" sha="23924352" -->
  <!--@exalt Object id="Tezutsu Hanabi 2" type="0x4B7A" from="equip" sha="0cec64f4" -->
  <!--@exalt Object id="Perennial Cranium" type="0x4b96" from="equip" sha="a5f065b3" -->
  <!--@exalt Object id="Hanagasaku" type="0x4b9a" from="equip" sha="0a17e937" -->
  <!--@exalt Object id="2SorcererST1" type="0x4BA3" from="equip" sha="af5a8f9d" -->
  <!--@exalt Object id="Wavecrest Concertina" type="0x4dec" from="equip" sha="69fba3fd" -->
  <!--@exalt Object id="Snake Charmer Pungi" type="0x4dee" from="equip" sha="4ee29f1e" -->
  <!--@exalt Object id="Pharaoh's Requiem" type="0x4def" from="equip" sha="73951b02" -->
  <!--@exalt Object id="BardST1" type="0x4dfa" from="equip" sha="9c65c25e" -->
  <!--@exalt Object id="AoOOrb" type="0x4e01" from="equip" sha="5158ab37" -->
  <!--@exalt Object id="AoOLute" type="0x4e03" from="equip" sha="7ef2cb7d" -->
  <!--@exalt Object id="AoOSeal" type="0x4e05" from="equip" sha="e175f510" -->
  <!--@exalt Object id="AoOShield" type="0x4f33" from="equip" sha="938957bb" -->
  <!--@exalt Object id="AoOQuiver" type="0x4f34" from="equip" sha="ea9e181f" -->
  <!--@exalt Object id="2WizardST1" type="0x4f4f" from="equip" sha="192f93b3" -->
  <!--@exalt Object id="Tezutsu Hanabi" type="0x4ff2" from="equip" sha="4ce1912b" -->
  <!--@exalt Object id="Rain Maker" type="0x5000" from="equip" sha="3eab1cb6" -->
  <!--@exalt Object id="Taiko Drums" type="0x507d" from="equip" sha="6aed302a" -->
  <!--@exalt Object id="Elegant Parasol" type="0x507e" from="equip" sha="9da93578" -->
  <!--@exalt Object id="Cloak of the Deep" type="0x5193" from="equip" sha="6a639882" -->
  <!--@exalt Object id="Doom's Emblem" type="0x5199" from="equip" sha="ebe2d40d" -->
  <!--@exalt Object id="Skull of Restless Souls" type="0x519d" from="equip" sha="81f24484" -->
  <!--@exalt Object id="Evolutionary Records" type="0x51a4" from="equip" sha="c3708ef9" -->
  <!--@exalt Object id="Runes of Knowledge" type="0x51a5" from="equip" sha="13283846" -->
  <!--@exalt Object id="Cavalry Lance" type="0x51a8" from="equip" sha="2cd07f15" -->
  <!--@exalt Object id="Mace of the Pumpkin Effigy" type="0x51aa" from="equip" sha="df73969a" -->
  <!--@exalt Object id="Deep Sea Abyss Cloak Proc 1" type="0x51ad" from="equip" sha="e5d9607c" -->
  <!--@exalt Object id="Deep Sea Abyss Cloak Proc 2" type="0x51ae" from="equip" sha="da300837" -->
  <!--@exalt Object id="Carboniferous Tome Proc 1" type="0x51af" from="equip" sha="3d1fdb37" -->
  <!--@exalt Object id="Carboniferous Tome Proc 2" type="0x51b0" from="equip" sha="d2bbc9e1" -->
  <!--@exalt Object id="Carboniferous Tome Proc 3" type="0x51b1" from="equip" sha="ed88ec80" -->
  <!--@exalt Object id="Pollen Incendiary" type="0x51b5" from="equip" sha="3c6e0ca0" -->
  <!--@exalt Object id="AoOTrap" type="0x51e2" from="equip" sha="4e3b236e" -->
  <!--@exalt Object id="AoOWaki" type="0x520a" from="equip" sha="536b2c52" -->
  <!--@exalt Object id="AoOSkull" type="0x5212" from="equip" sha="c9fb1ca9" -->
  <!--@exalt Object id="AoOScepterProc" type="0x5224" from="equip" sha="a24b118e" -->
  <!--@exalt Object id="AoOStarProc" type="0x5225" from="equip" sha="5044e32d" -->
  <!--@exalt Object id="StarTest" type="0x5279" from="equip" sha="3358efe9" -->
  <!--@exalt Object id="tD Waki" type="0x5280" from="equip" sha="74428d20" -->
  <!--@exalt Object id="tD WakiProcA" type="0x5281" from="equip" sha="6114d469" -->
  <!--@exalt Object id="tD WakiProcB" type="0x5282" from="equip" sha="c04bb6fa" -->
  <!--@exalt Object id="tD WakiProcC" type="0x528f" from="equip" sha="e8d7fec1" -->
  <!--@exalt Object id="2ArcherST1" type="0x52c3" from="equip" sha="5101fae1" -->
  <!--@exalt Object id="2ArcherST1A" type="0x52c4" from="equip" sha="b6b0f23e" -->
  <!--@exalt Object id="2ArcherST1B" type="0x52c5" from="equip" sha="ed58dbf8" -->
  <!--@exalt Object id="AoOPrism" type="0x52da" from="equip" sha="95d7610a" -->
  <!--@exalt Object id="2SamuraiST1" type="0x52e5" from="equip" sha="bf54ee53" -->
  <!--@exalt Object id="AoOTome" type="0x52eb" from="equip" sha="02c0cf0f" -->
  <!--@exalt Object id="AoOCloak" type="0x52ec" from="equip" sha="7cc97f6a" -->
  <!--@exalt Object id="Primal Arcana Proc" type="0x5625" from="equip" sha="1ebabdd4" -->
  <!--@exalt Object id="2KnightST1" type="0x57ba" from="equip" sha="3daec0b1" -->
  <!--@exalt Object id="3TricksterST1" type="0x57EB" from="equip" sha="a8c17d28" -->
  <!--@exalt Object id="3TricksterST3 Proc A" type="0x57EE" from="equipSubs" sha="8ae5e8ce" -->
  <!--@exalt Object id="3TricksterST3 Proc B" type="0x57EF" from="equipSubs" sha="9d40cad3" -->
  <!--@exalt Object id="3TricksterST3 Proc C" type="0x57F0" from="equipSubs" sha="e7704096" -->
  <Object type="0x57FA" id="3MysticST1">
      <DisplayId>Cosmic Astrolabe</DisplayId>
      <Class>Equipment</Class>
      <Item />
      <Texture>
        <File>exaltLofiObj3</File>
        <Index>3023</Index>
      </Texture>
      <SlotType>21</SlotType>
      <Description>A glassy projection of arcanic lights provide an accurate chart of the stars beyond the Realm. Through a careful process of measurement and divination, one can travel along ley lines of starlight to reach worlds unknown. </Description>
      <Sound>spell/magic_nova</Sound>
      <ExtraTooltipData>
        <EffectInfo description="Emit flaming stars for 185-315 damage plus 1 damage for every ATT over 50." name="Star Fire" />
        <EffectInfo description="Gain additional stars while Energized." name="Empowerment" />
        <EffectInfo description="Apply 1 Hex stacking up to 100" name="On enemy hit" />
      </ExtraTooltipData>
      <Ability name="Space Warp">
        <Texture>
          <File>exaltLofiObj3</File>
          <Index>3026</Index>
        </Texture>
        <Activate maxDistance="13">Teleport</Activate>
        <Activate radius="5.6" baseDamage="400" stackDamage="10" stackMultiplier="0.01" scalingStat="ATT" statModScalingMin="50" statModBaseDamage="5" statModStackDamage="0.15" statModRadius="0.1">DetonateHex</Activate>
        <ExtraTooltipData>
          <EffectInfo description="Curse enemies for 4 seconds within 5.6 tiles." name="Solar Flare" />
          <EffectInfo description="Duration increases to 6.5 seconds while wearing Nebular Rod" name="Empowerment" />
        </ExtraTooltipData>
        <OnEnemyHitActivate ignoreOnTooltip="true" proc="1" cooldown="0" effect="Hex" duration="3">ApplyCondition</OnEnemyHitActivate>
        <Activate stat="MAXMP" amount="-50" duration="5">StatBoostSelf</Activate>
        <MpCost>180</MpCost>
        <SwitchTime>1.0</SwitchTime>
        <OnPlayerAbilityActivate proc="1" cooldown="0" mustNotWear="0x57F9" condDuration="4.0" condEffect="Curse" radius="5.6" color="0xFFEA00" wisMin="-1">EffectBlast</OnPlayerAbilityActivate>
        <OnPlayerAbilityActivate proc="1" cooldown="0" mustWear="0x57F9" condDuration="6.5" condEffect="Curse" radius="5.6" color="0xFFEA00" wisMin="-1">EffectBlast</OnPlayerAbilityActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="MP Debuff" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="000" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="MP Debuff" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="060" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="MP Debuff" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="120" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="MP Debuff" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="180" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="MP Debuff" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="240" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="MP Debuff" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="300" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="Energized" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="015" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="Energized" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="075" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="Energized" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="135" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="Energized" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="195" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="Energized" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="255" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="Energized" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="315" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
      </Ability>
      <Ability name="Time Warp">
        <Texture>
          <File>exaltLofiObj3</File>
          <Index>3027</Index>
        </Texture>
        <Activate maxDistance="13">Teleport</Activate>
        <Activate radius="5.6" baseDamage="400" stackDamage="10" stackMultiplier="0.01" scalingStat="ATT" statModScalingMin="50" statModBaseDamage="5" statModStackDamage="0.15" statModRadius="0.1">DetonateHex</Activate>
        <Activate condDuration="6" radius="5.6" condEffect="Stasis" collapseEffect="true" wisMin="-1">EffectBlast</Activate>
        <Activate stat="MAXMP" amount="-50" duration="5">StatBoostSelf</Activate>
        <OnEnemyHitActivate ignoreOnTooltip="true" proc="1" cooldown="0" effect="Hex" duration="3">ApplyCondition</OnEnemyHitActivate>
        <MpCost>180</MpCost>
        <SwitchTime>1.0</SwitchTime>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="MP Debuff" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="000" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="MP Debuff" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="060" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="MP Debuff" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="120" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="MP Debuff" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="180" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="MP Debuff" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="240" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="MP Debuff" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="300" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="Energized" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="015" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="Energized" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="075" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="Energized" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="135" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="Energized" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="195" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="Energized" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="255" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
        <OnPlayerShootActivate proc="1" cooldown="0.4" requiredConditions="Energized" arcGap="0" gapAngle="0" gapTiles="0" maxDistance="0.001" minDistance="0.001" numShots="1" offsetAngle="315" targetMouse="false" type="0x57FB" scalingStat="ATT" statModScalingMin="50" statModDamage="1" statModNumShots="0.0000001">BulletCreate</OnPlayerShootActivate>
      </Ability>
      <Usable />
      <Soulbound />
      <XPBonus>7</XPBonus>
      <BagType>8</BagType>
      <Labels>EQUIPMENT,ABILITY,ORB,STATMOD,ST,TAB_ST,ST_ABILITY,STGEN_3,POWERTIER_SS,XPBONUS,MPCOST</Labels>
      </Object>
  <!--@exalt Object id="3MysticST1 Proc" type="0x57FB" from="equipSubs" sha="4c03e30a" -->
  <!--@exalt Object id="Jade Storm" type="0x5b1e" from="equip" sha="58b31a00" -->
  <!--@exalt Object id="Cloak of the Mad God" type="0x5b1f" from="equip" sha="dcca50da" -->
  <!--@exalt Object id="Shield of Flowing Clarity" type="0x5b20" from="equip" sha="6939717f" -->
  <!--@exalt Object id="Random Spell Extraction Device" type="0x5b22" from="equip" sha="3619d091" -->
  <!--@exalt Object id="Mirror Cloak" type="0x5b27" from="equip" sha="d450b65f" -->
  <!--@exalt Object id="Archerang" type="0x5b29" from="equip" sha="50519f71" -->
  <!--@exalt Object id="Spelling Spell" type="0x5b2b" from="equip" sha="6d0aea55" -->
  <!--@exalt Object id="Tome of Moral Support" type="0x5b2d" from="equip" sha="091e4997" -->
  <!--@exalt Object id="Challenger Helm" type="0x5b2f" from="equip" sha="cc110773" -->
  <!--@exalt Object id="Shield of Pogmur" type="0x5b30" from="equip" sha="01e1bba0" -->
  <!--@exalt Object id="Seal of Eternal Life" type="0x5b32" from="equip" sha="f5ebc245" -->
  <!--@exalt Object id="Lightning in a Bottle" type="0x5b33" from="equip" sha="22748d0d" -->
  <!--@exalt Object id="Epiphany Skull" type="0x5b35" from="equip" sha="77960469" -->
  <!--@exalt Object id="Helium Trap" type="0x5b37" from="equip" sha="eb558951" -->
  <!--@exalt Object id="Karma Orb" type="0x5b38" from="equip" sha="449690a3" -->
  <!--@exalt Object id="Fool's Prism" type="0x5b39" from="equip" sha="f44a8c1f" -->
  <!--@exalt Object id="Honey Scepter Supreme" type="0x5b3a" from="equip" sha="6ff443ec" -->
  <!--@exalt Object id="Unshuriken" type="0x5b3b" from="equip" sha="9e5cc5eb" -->
  <!--@exalt Object id="NSFWakizashi" type="0x5b3d" from="equip" sha="fa44d167" -->
  <!--@exalt Object id="Ocular Entrapment" type="0x5bd8" from="equip" sha="6b070176" -->
  <!--@exalt Object id="KnightST1" type="0x5be0" from="equip" sha="4d889322" -->
  <!--@exalt Object id="Pandemic Poison" type="0x5c47" from="equip" sha="5b9e7347" -->
  <!--@exalt Object id="Command Cornea" type="0x5cbe" from="equip" sha="4eb0fb44" -->
  <!--@exalt Object id="Sinister Syringes" type="0x5cc1" from="equip" sha="66e35f8f" -->
  <!--@exalt Object id="Overwhelming Axehead" type="0x5d6b" from="equip" sha="79b0db98" -->
  <!--@exalt Object id="Motivational Megaphone" type="0x5d6c" from="equip" sha="a7e38c6f" -->
  <!--@exalt Object id="Painbow" type="0x6215" from="equip" sha="8dcc21cd" -->
  <!--@exalt Object id="Botany Book" type="0x6219" from="equip" sha="f537eedb" -->
  <!--@exalt Object id="Interregnum Quiver" type="0x6371" from="equip" sha="6a8f48f4" -->
  <!--@exalt Object id="Quiver of Dazing Love" type="0x6407" from="equip" sha="cc8564c5" -->
  <!--@exalt Object id="HTricksterST1" type="0x6484" from="equip" sha="1bf052f7" -->
  <!--@exalt Object id="HArcherST1" type="0x648b" from="equip" sha="b4370098" -->
  <!--@exalt Object id="HPaladinST1" type="0x6492" from="equip" sha="f1c4e86f" -->
  <!--@exalt Object id="HMysticST1" type="0x6498" from="equip" sha="14e4b69a" -->
  <!--@exalt Object id="HWizardST1" type="0x64a0" from="equip" sha="0700d206" -->
  <!--@exalt Object id="Sulfuric Stone" type="0x6611" from="equip" sha="6112e4f9" -->
  <!--@exalt Object id="Joker Timbrel" type="0x6692" from="equip" sha="6c1cd72b" -->
  <!--@exalt Object id="Dragon Mace" type="0x6693" from="equip" sha="fa3bc7fe" -->
  <!--@exalt Object id="Tome of the Dragon" type="0x6696" from="equip" sha="488d7743" -->
  <!--@exalt Object id="Dragon Slayer" type="0x6697" from="equip" sha="dffe582d" -->
  <!--@exalt Object id="The Heart of the Dragon" type="0x6698" from="equip" sha="b2d42789" -->
  <!--@exalt Object id="Vindication Prism" type="0x66A2" from="equip" sha="4c8aff5d" -->
  <!--@exalt Object id="Vindication Sheath" type="0x66A3" from="equip" sha="5c3c305a" -->
  <!--@exalt Object id="Vindication Orb" type="0x66A4" from="equip" sha="a92b25ae" -->
  <!--@exalt Object id="Vindication Star" type="0x66A5" from="equip" sha="a4a1e75f" -->
  <!--@exalt Object id="Vindication Sheath Proc Attack" type="0x66A9" from="equipSubs" sha="727293a5" -->
  <!--@exalt Object id="Vindication Star Proc Attack" type="0x66AB" from="equipSubs" sha="79643643" -->
  <!--@exalt Object id="Vindication Star Proc Attack B" type="0x66AC" from="equipSubs" sha="14dfec27" -->
  <!--@exalt Object id="3PaladinST1" type="0x67C5" from="equip" sha="f376bc22" -->
  <!--@exalt Object id="3SamuraiST1" type="0x67CE" from="equip" sha="e14a137b" -->
  <!--@exalt Object id="Symbol of the Lost Proc A" type="0x67D9" from="equipSubs" sha="1a8d0151" -->
  <!--@exalt Object id="Symbol of the Lost Proc B" type="0x67DA" from="equipSubs" sha="38ea749c" -->
  <!--@exalt Object id="Symbol of the Lost Proc C" type="0x67DB" from="equipSubs" sha="1707e8ae" -->
  <!--@exalt Object id="Symbol of the Lost Proc D" type="0x67DC" from="equipSubs" sha="520d75e2" -->
  <!--@exalt Object id="Symbol of the Lost Proc E" type="0x67DD" from="equipSubs" sha="5a956eeb" -->
  <!--@exalt Object id="Symbol of the Lost Proc F" type="0x67DE" from="equipSubs" sha="56b5dee1" -->
  <!--@exalt Object id="Sublimation Sidearm Proc A" type="0x67E6" from="equipSubs" sha="d126ca1c" -->
  <!--@exalt Object id="Sublimation Sidearm Proc B" type="0x67E7" from="equipSubs" sha="3faf5aa4" -->
  <!--@exalt Object id="Sublimation Sidearm Proc C" type="0x67E8" from="equipSubs" sha="92d5beb8" -->
  <!--@exalt Object id="3NinjaST1" type="0x686a" from="equip" sha="4d6e7433" -->
  <!--@exalt Object id="3PriestST1" type="0x686e" from="equip" sha="67c9aa84" -->
  <!--@exalt Object id="Wandering Souls Spell" type="0x6e51" from="equip" sha="2514250f" -->
  <!--@exalt Object id="Bottled Lemonade" type="0x6F40" from="equip" sha="d6336141" -->
  <!--@exalt Object id="Spell of Galactic Creation" type="0x7080" from="equip" sha="714d2beb" -->
  <!--@exalt Object id="Tome of Sacred Thought" type="0x7081" from="equip" sha="01a6b506" -->
  <!--@exalt Object id="Quiver of Gaia" type="0x7082" from="equip" sha="9b05426b" -->
  <!--@exalt Object id="Cloak of Emptiness" type="0x7083" from="equip" sha="d6223e48" -->
  <!--@exalt Object id="Helm of Imperial Right" type="0x7084" from="equip" sha="47f765b7" -->
  <!--@exalt Object id="Shield of Belligerence" type="0x7085" from="equip" sha="bc3cc013" -->
  <!--@exalt Object id="Seal of Righteous Victory" type="0x7086" from="equip" sha="136e4b0c" -->
  <!--@exalt Object id="Grimhydra Poison" type="0x7087" from="equip" sha="978dafbb" -->
  <!--@exalt Object id="Sacrilege Skull" type="0x7088" from="equip" sha="18b49def" -->
  <!--@exalt Object id="Mantlecrusher Trap" type="0x7089" from="equip" sha="2cf81870" -->
  <!--@exalt Object id="Realitylapse Orb" type="0x7090" from="equip" sha="f8734d33" -->
  <!--@exalt Object id="Prism of Mindscapes" type="0x7091" from="equip" sha="5580b9bf" -->
  <!--@exalt Object id="Scepter of Luminous Winds" type="0x7092" from="equip" sha="1043e9d0" -->
  <!--@exalt Object id="Circle of Unity" type="0x7093" from="equip" sha="939e764e" -->
  <!--@exalt Object id="Paragon Wakizashi" type="0x7094" from="equip" sha="624d71db" -->
  <!--@exalt Object id="Gambler's Fate" type="0x709e" from="equip" sha="844de2ea" -->
  <!--@exalt Object id="Chaotic Scripture" type="0x70a3" from="equip" sha="f7a7d294" -->
  <!--@exalt Object id="Genesis Spell" type="0x70a8" from="equip" sha="b3241039" -->
  <!--@exalt Object id="Ballistic Star" type="0x70af" from="equip" sha="fa8b9148" -->
  <!--@exalt Object id="Oryx's Escutcheon" type="0x70b5" from="equip" sha="55d34420" -->
  <!--@exalt Object id="Sewer Cocktail" type="0x716c" from="equip" sha="17eff0b9" -->
  <!--@exalt Object id="Murky Toxin" type="0x7170" from="equip" sha="4bc10eca" -->
  <!--@exalt Object id="Trap of the Blood Spirit" type="0x73ce" from="equip" sha="cff478d4" -->
  <!--@exalt Object id="Orb of Terror" type="0x73cf" from="equip" sha="0a95b115" -->
  <!--@exalt Object id="Clover Star" type="0x7416" from="equip" sha="ee7a4efc" -->
  <!--@exalt Object id="Snowstorm Engraving Projectiles" type="0x74FC" from="equip" sha="d6916182" -->
  <!--@exalt Object id="Helm of the Juggernaut - Midas" type="0x7555" from="equip" sha="a6a0629e" -->
  <!--@exalt Object id="Helm of the Juggernaut - Jade" type="0x7556" from="equip" sha="eb74a777" -->
  <!--@exalt Object id="Helm of the Juggernaut - Chaos" type="0x7557" from="equip" sha="7a28ad9c" -->
  <!--@exalt Object id="Quiver of Thunder - Overcharged" type="0x7559" from="equip" sha="c9d28b98" -->
  <!--@exalt Object id="Orb of Conflict - Chaos" type="0x755a" from="equip" sha="a53c8313" -->
  <!--@exalt Object id="2KenseiST2O" type="0x7944" from="equip" sha="a7bcde87" -->
  <!--@exalt Object id="2KenseiST2P" type="0x7945" from="equip" sha="fcdef210" -->
  <!--@exalt Object id="2KenseiST2Q" type="0x7946" from="equip" sha="b56c8043" -->
  <!--@exalt Object id="tD Cloak Proc Shiny" type="0x79B0" from="equip" sha="ce835e09" -->
  <!--@exalt Object id="Mad God Proc Shiny" type="0x79B2" from="equip" sha="002ac255" -->
  <!--@exalt Object id="Sigil of the Chicken" type="0x7b6a" from="equip" sha="9acc5981" -->
  <!--@exalt Object id="Sigil of the Bunny" type="0x7b6b" from="equip" sha="b3668f99" -->
  <!--@exalt Object id="Sigil of the Skunk" type="0x7b6c" from="equip" sha="e3e0be7e" -->
  <!--@exalt Object id="Sigil of the Fox" type="0x7b6d" from="equip" sha="9bc20d5e" -->
  <!--@exalt Object id="Sigil of the Wolf" type="0x7b6e" from="equip" sha="52e3ab55" -->
  <!--@exalt Object id="Sigil of the Boar" type="0x7b70" from="equip" sha="44f08312" -->
  <!--@exalt Object id="Sigil of the Horse" type="0x7b71" from="equip" sha="be9f3bf9" -->
  <!--@exalt Object id="Sigil of the Rhino" type="0x7b72" from="equip" sha="e714e191" -->
  <!--@exalt Object id="Sharktooth Sigil" type="0x7b73" from="equip" sha="abdf6857" -->
  <!--@exalt Object id="Silken Sigil" type="0x7b77" from="equip" sha="5bca515c" -->
  <!--@exalt Object id="Draconic Insignia" type="0x7b7b" from="equip" sha="b071e8ad" -->
  <!--@exalt Object id="Swarmlord's Sigil" type="0x7b7c" from="equip" sha="ba2b8dbf" -->
  <!--@exalt Object id="Crystalline Sigil" type="0x7ba0" from="equip" sha="7bd75de2" -->
  <!--@exalt Object id="DruidST1" type="0x7ba1" from="equip" sha="83de40e3" -->
  <!--@exalt Object id="AoO Sigil" type="0x7ba2" from="equip" sha="d962c00f" -->
  <!--@exalt Object id="Sigil of the Rubber Duck" type="0x7ba3" from="equip" sha="4997fc1b" -->
  <!--@exalt Object id="Legion Elite Sigil" type="0x7ba4" from="equip" sha="be95b07d" -->
  <!--@exalt Object id="Sigil of the Reindeer" type="0x7ba5" from="equip" sha="bbe0c972" -->
  <!--@exalt Object id="3HuntressST1" type="0x7eb6" from="equip" sha="1da0d789" -->
  <!--@exalt Object id="Wedding Dress Explosion" type="0x7eb8" from="equip" sha="3cc40d55" -->
  <!--@exalt Object id="3WarriorST1" type="0x7ebb" from="equip" sha="539eb109" -->
  <!--@exalt Object id="HNecroST1" type="0x7ee5" from="equip" sha="02b252eb" -->
  <!--@exalt Object id="WarriorST1" type="0x7fbb" from="equip" sha="1f058c9a" -->
  <!--@exalt Object id="Eternal Star" type="0x8620" from="equip" sha="b9eae150" -->
  <!--@exalt Object id="Sweetcut Wakizashi" type="0x8623" from="equip" sha="69050257" -->
  <!--@exalt Object id="HTT Quiver Shiny Proc 1" type="0x89BE" from="equip" sha="9b3fcfbb" -->
  <!--@exalt Object id="HTT Quiver Shiny Proc 2" type="0x89BF" from="equip" sha="796ea31f" -->
  <!--@exalt Object id="HTT Quiver Shiny Proc 3" type="0x89C0" from="equip" sha="eb3cd3f5" -->
  <!--@exalt Object id="HTT Quiver Shiny Proc 4" type="0x89C1" from="equip" sha="b6364718" -->
  <!--@exalt Object id="S.H.I.N.Y. Q.U.I.V.E.R." type="0x928C" from="equip" sha="5e533186" -->
  <!--@exalt Object id="Shiny Kaiken" type="0x928D" from="equip" sha="7612e73a" -->
  <!--@exalt Object id="Not Shiny Trap of the Vile Spirit" type="0x928E" from="equip" sha="1261429e" -->
  <!--@exalt Object id="Shiny Snake Skin Shield" type="0x928F" from="equip" sha="34b97fae" -->
  <!--@exalt Object id="Shiny Trap of the Vile Spirit" type="0x932B" from="equip" sha="167516c3" -->
  <!--@exalt Object id="Fooled Prism" type="0x9339" from="equip" sha="82ff7c25" -->
  <!--@exalt Object id="Cloak of the Night Thief (SB)" type="0x943A" from="equip" sha="23a3e2f0" -->
  <!--@exalt Object id="Cloak of the Red Agent (SB)" type="0x943B" from="equip" sha="e0cdb24a" -->
  <!--@exalt Object id="Cloak of Endless Twilight (SB)" type="0x943C" from="equip" sha="1ddf75d4" -->
  <!--@exalt Object id="Cloak of Ghostly Concealment (SB)" type="0x943D" from="equip" sha="b4354617" -->
  <!--@exalt Object id="Elvencraft Quiver (SB)" type="0x943E" from="equip" sha="4f2e6788" -->
  <!--@exalt Object id="Magesteel Quiver (SB)" type="0x943F" from="equip" sha="d9a9f945" -->
  <!--@exalt Object id="Golden Quiver (SB)" type="0x9440" from="equip" sha="afcced0b" -->
  <!--@exalt Object id="Quiver of Elvish Mastery (SB)" type="0x9441" from="equip" sha="a9dd0775" -->
  <!--@exalt Object id="Scorching Blast Spell (SB)" type="0x9442" from="equip" sha="8edf3726" -->
  <!--@exalt Object id="Destruction Sphere Spell (SB)" type="0x9443" from="equip" sha="69a2fe46" -->
  <!--@exalt Object id="Magic Nova Spell (SB)" type="0x9444" from="equip" sha="b4dbaa79" -->
  <!--@exalt Object id="Elemental Detonation Spell (SB)" type="0x9445" from="equip" sha="e61555a8" -->
  <!--@exalt Object id="Tome of Rejuvenation (SB)" type="0x9446" from="equip" sha="54769ef3" -->
  <!--@exalt Object id="Tome of Renewing (SB)" type="0x9447" from="equip" sha="54f9bc69" -->
  <!--@exalt Object id="Tome of Divine Favor (SB)" type="0x9448" from="equip" sha="bbcc43ea" -->
  <!--@exalt Object id="Tome of Holy Guidance (SB)" type="0x9449" from="equip" sha="43e5e242" -->
  <!--@exalt Object id="Red Iron Helm (SB)" type="0x944A" from="equip" sha="e57eaadc" -->
  <!--@exalt Object id="Steel Helm (SB)" type="0x944B" from="equip" sha="841d2e41" -->
  <!--@exalt Object id="Golden Helm (SB)" type="0x944C" from="equip" sha="637e5d3c" -->
  <!--@exalt Object id="Helm of the Great General (SB)" type="0x944D" from="equip" sha="290a8c36" -->
  <!--@exalt Object id="Reinforced Shield (SB)" type="0x944E" from="equip" sha="3703cce7" -->
  <!--@exalt Object id="Golden Shield (SB)" type="0x944F" from="equip" sha="a5c52464" -->
  <!--@exalt Object id="Mithril Shield (SB)" type="0x9450" from="equip" sha="84ac86a4" -->
  <!--@exalt Object id="Colossus Shield (SB)" type="0x9451" from="equip" sha="50794aab" -->
  <!--@exalt Object id="Seal of the Aspirant (SB)" type="0x9452" from="equip" sha="6b957ae4" -->
  <!--@exalt Object id="Seal of the Divine (SB)" type="0x9453" from="equip" sha="01b91f4c" -->
  <!--@exalt Object id="Seal of the Holy Warrior (SB)" type="0x9454" from="equip" sha="d7eea189" -->
  <!--@exalt Object id="Seal of the Blessed Champion (SB)" type="0x9455" from="equip" sha="31f7dfd8" -->
  <!--@exalt Object id="Stingray Poison (SB)" type="0x9456" from="equip" sha="e474855e" -->
  <!--@exalt Object id="Felwasp Toxin (SB)" type="0x9457" from="equip" sha="c7952094" -->
  <!--@exalt Object id="Nightwing Venom (SB)" type="0x9458" from="equip" sha="e4120cf5" -->
  <!--@exalt Object id="Baneserpent Poison (SB)" type="0x9459" from="equip" sha="13cfcea5" -->
  <!--@exalt Object id="Soul Siphon Skull (SB)" type="0x945A" from="equip" sha="9e26d767" -->
  <!--@exalt Object id="Essence Tap Skull (SB)" type="0x945B" from="equip" sha="293a1dad" -->
  <!--@exalt Object id="Lifedrinker Skull (SB)" type="0x945C" from="equip" sha="c7b33ad3" -->
  <!--@exalt Object id="Bloodsucker Skull (SB)" type="0x945D" from="equip" sha="278dcb06" -->
  <!--@exalt Object id="Savage Trap (SB)" type="0x945E" from="equip" sha="52c617a4" -->
  <!--@exalt Object id="Demonhunter Trap (SB)" type="0x945F" from="equip" sha="896973a2" -->
  <!--@exalt Object id="Dragonstalker Trap (SB)" type="0x9460" from="equip" sha="21e36689" -->
  <!--@exalt Object id="Giantcatcher Trap (SB)" type="0x9461" from="equip" sha="a11322f4" -->
  <!--@exalt Object id="Neutralization Orb (SB)" type="0x9462" from="equip" sha="3f512d93" -->
  <!--@exalt Object id="Timelock Orb (SB)" type="0x9463" from="equip" sha="893888c5" -->
  <!--@exalt Object id="Banishment Orb (SB)" type="0x9464" from="equip" sha="c7df4ca6" -->
  <!--@exalt Object id="Planefetter Orb (SB)" type="0x9465" from="equip" sha="b8f1bb72" -->
  <!--@exalt Object id="Hallucination Prism (SB)" type="0x9466" from="equip" sha="1612f8b9" -->
  <!--@exalt Object id="Prism of Figments (SB)" type="0x9467" from="equip" sha="152b6525" -->
  <!--@exalt Object id="Prism of Phantoms (SB)" type="0x9468" from="equip" sha="da05240f" -->
  <!--@exalt Object id="Prism of Apparitions (SB)" type="0x9469" from="equip" sha="d2c43f83" -->
  <!--@exalt Object id="Arcblast Scepter (SB)" type="0x946a" from="equip" sha="3468120d" -->
  <!--@exalt Object id="Cloudflash Scepter (SB)" type="0x946b" from="equip" sha="f53bdee5" -->
  <!--@exalt Object id="Scepter of Skybolts (SB)" type="0x946C" from="equip" sha="6ef68ddf" -->
  <!--@exalt Object id="Scepter of Storms (SB)" type="0x946D" from="equip" sha="b6295104" -->
  <!--@exalt Object id="Silver Star (SB)" type="0x946E" from="equip" sha="640c2a3a" -->
  <!--@exalt Object id="Wind Circle (SB)" type="0x946F" from="equip" sha="feae5193" -->
  <!--@exalt Object id="Magic Nova Spell BulletNova" type="0x954E" from="equip" sha="ef65b48e" -->
  <!--@exalt Object id="Magic Nova Spell DamageNova" type="0x954F" from="equip" sha="71706d66" -->
  <!--@exalt Object id="Ice Star (SB)" type="0x9574" from="equip" sha="2869700e" -->
  <!--@exalt Object id="Doom Circle (SB)" type="0x9575" from="equip" sha="a97e770e" -->
  <!--@exalt Object id="Enforced Wakizashi (SB)" type="0x9576" from="equip" sha="a29637ff" -->
  <!--@exalt Object id="Turquoise Wakizashi (SB)" type="0x9577" from="equip" sha="9e0d0026" -->
  <!--@exalt Object id="Jade-Imbued Wakizashi (SB)" type="0x9578" from="equip" sha="8e188a9e" -->
  <!--@exalt Object id="Royal Wakizashi (SB)" type="0x9579" from="equip" sha="3bda4420" -->
  <!--@exalt Object id="Silver Lute (SB)" type="0x957A" from="equip" sha="4081ef7f" -->
  <!--@exalt Object id="Battle Lute (SB)" type="0x957B" from="equip" sha="8f341fad" -->
  <!--@exalt Object id="Regal Lute (SB)" type="0x957C" from="equip" sha="04231678" -->
  <!--@exalt Object id="Skyward Lute (SB)" type="0x957D" from="equip" sha="b14f9582" -->
  <!--@exalt Object id="Specialist Mace (SB)" type="0x957E" from="equip" sha="f2332b16" -->
  <!--@exalt Object id="Adept Mace (SB)" type="0x957F" from="equip" sha="a572a57d" -->
  <!--@exalt Object id="Monarch Mace (SB)" type="0x9580" from="equip" sha="a2aa30ef" -->
  <!--@exalt Object id="Sovereign Mace (SB)" type="0x9581" from="equip" sha="b31a3220" -->
  <!--@exalt Object id="Haze Sheath (SB)" type="0x9582" from="equip" sha="90f19fc4" -->
  <!--@exalt Object id="Ichor Sheath (SB)" type="0x9583" from="equip" sha="ad07bf12" -->
  <!--@exalt Object id="Serpentine Sheath (SB)" type="0x9584" from="equip" sha="02479c58" -->
  <!--@exalt Object id="Great Shinobi Sheath (SB)" type="0x9585" from="equip" sha="6e8d46f9" -->
  <!--@exalt Object id="Fractured Gemstone Wakizashi Shiny" type="0x9594" from="equip" sha="7bedacbe" -->
  <!--@exalt Object id="Scholar's Seal Shiny" type="0x9596" from="equip" sha="2b1ab023" -->
  <!--@exalt Object id="Oryx's Escutcheon Shiny" type="0x9599" from="equip" sha="ff010924" -->
  <!--@exalt Object id="Chaotic Scripture Shiny" type="0x959a" from="equip" sha="77f36a58" -->
  <!--@exalt Object id="Gambler's Fate Shiny" type="0x959b" from="equip" sha="c1dd27c9" -->
  <!--@exalt Object id="Genesis Spell Shiny" type="0x9664" from="equip" sha="1705c6c7" -->
  <!--@exalt Object id="Ballistic Star Shiny" type="0x9665" from="equip" sha="2a220f9a" -->
  <!--@exalt Object id="Orb of Sweet Demise Shiny" type="0x9666" from="equip" sha="e36f7eca" -->
  <!--@exalt Object id="StarTest Shiny" type="0x966F" from="equip" sha="769e5645" -->
  <!--@exalt Object id="Incubation Mace Shiny" type="0x9673" from="equip" sha="8e76f60a" -->
  <!--@exalt Object id="Scepter of Fulmination Shiny" type="0x9678" from="equip" sha="0daaeac5" -->
  <!--@exalt Object id="Refraction Proc Shiny" type="0x967c" from="equip" sha="7db89a62" -->
  <!--@exalt Object id="Refraction Cloak Shiny" type="0x967d" from="equip" sha="593ca1b9" -->
  <!--@exalt Object id="Mighty Stein Shiny" type="0x9681" from="equip" sha="ec745443" -->
  <!--@exalt Object id="Jade Storm Shiny" type="0x9691" from="equip" sha="3686bfa5" -->
  <!--@exalt Object id="Brain Cube Shiny" type="0x9693" from="equip" sha="9b65f71b" -->
  <!--@exalt Object id="Coral Venom Trap Shiny" type="0x9699" from="equip" sha="4e246ca4" -->
  <!--@exalt Object id="Pharaoh's Requiem Shiny" type="0x969C" from="equip" sha="58a97ca3" -->
  <!--@exalt Object id="Sigil of the Horse (SB)" type="0x9FC9" from="equip" sha="711787a1" -->
  <!--@exalt Object id="Sigil of the Boar (SB)" type="0x9FCA" from="equip" sha="a47f1865" -->
  <!--@exalt Object id="Sigil of the Wolf (SB)" type="0x9FCB" from="equip" sha="539cb5ee" -->
  <!--@exalt Object id="Sigil of the Fox (SB)" type="0x9FCC" from="equip" sha="ef3f10dc" -->
  <!--@exalt Object id="Motivational Megaphone Shiny" type="0xA20A" from="equip" sha="d2a36cd7" -->
  <!--@exalt Object id="Ghostly Prism Shiny" type="0xA20D" from="equip" sha="e8b8fdd6" -->
  <!--@exalt Object id="Perennial Cranium Shiny" type="0xA210" from="equip" sha="e7071d0f" -->
  <!--@exalt Object id="E2ArcherST1" type="0xA281" from="equip" sha="24126569" -->
  <!--@exalt Object id="E2PaladinST1" type="0xA2C4" from="equip" sha="628a4659" -->
  <!--@exalt Object id="Fresh Breeze Quiver Proc 1" type="0xA2CC" from="equip" sha="4ae26be5" -->
  <!--@exalt Object id="Fresh Breeze Quiver Proc 2" type="0xA2CD" from="equip" sha="b5a78fa2" -->
  <!--@exalt Object id="Fresh Breeze Quiver Proc 3" type="0xA2CE" from="equip" sha="e0ea3f10" -->
  <!--@exalt Object id="Fresh Breeze Quiver Proc 4" type="0xA2CF" from="equip" sha="98dfac78" -->
  <!--@exalt Object id="Fresh Breeze Quiver Proc 5" type="0xA2D0" from="equip" sha="50550f6f" -->
  <!--@exalt Object id="Eggsponential Scepter" type="0xA30B" from="equip" sha="46391790" -->
  <!--@exalt Object id="Wand of Hidden Knowledge Proc" type="0xA319" from="equip" sha="1be8e0fb" -->
  <!--@exalt Object id="E2SummonerST1" type="0xA324" from="equip" sha="42f1cdf7" -->
  <!--@exalt Object id="Legion Elite Cloak" type="0xA360" from="equip" sha="5268fbd8" -->
  <!--@exalt Object id="Legion Cloak Proc" type="0xA362" from="equip" sha="84d22096" -->
  <!--@exalt Object id="Legion Elite Quiver" type="0xA363" from="equip" sha="5745b199" -->
  <!--@exalt Object id="Legion Elite Spell" type="0xA365" from="equip" sha="91faed1f" -->
  <!--@exalt Object id="Legion Elite Tome" type="0xA367" from="equip" sha="9cefef96" -->
  <!--@exalt Object id="Legion Elite Helm" type="0xA368" from="equip" sha="0a50c0c9" -->
  <!--@exalt Object id="Legion Elite Shield" type="0xA369" from="equip" sha="a823f907" -->
  <!--@exalt Object id="Legion Elite Seal" type="0xA36B" from="equip" sha="f5fe14a2" -->
  <!--@exalt Object id="Legion Elite Poison" type="0xA36C" from="equip" sha="fbf6a060" -->
  <!--@exalt Object id="Legion Elite Skull" type="0xA36D" from="equip" sha="4a4e009b" -->
  <!--@exalt Object id="Legion Elite Scepter" type="0xA36E" from="equip" sha="7a7e672c" -->
  <!--@exalt Object id="Legion Elite Star" type="0xA36F" from="equip" sha="831a6a9b" -->
  <!--@exalt Object id="Legion Elite Wakizashi" type="0xA371" from="equip" sha="ba0ae689" -->
  <!--@exalt Object id="Legion Elite Sheath" type="0xA373" from="equip" sha="73da70a1" -->
  <!--@exalt Object id="Legion Elite Trap" type="0xA375" from="equip" sha="94c26b74" -->
  <!--@exalt Object id="Legion Elite Drums" type="0xA376" from="equip" sha="85955c1f" -->
  <!--@exalt Object id="Legion Elite Orb" type="0xA377" from="equip" sha="19fe4957" -->
  <!--@exalt Object id="Legion Elite Prism" type="0xA378" from="equip" sha="c64e6390" -->
  <!--@exalt Object id="Legion Elite Mace" type="0xA379" from="equip" sha="e4737e97" -->
  <!--@exalt Object id="3SummonerST1" type="0xa41e" from="equip" sha="fdb3c2c7" -->
  <!--@exalt Object id="Scepter of the Transgressor" type="0xA531" from="equip" sha="bf5de2e2" -->
  <!--@exalt Object id="Esoteric Buckler" type="0xA532" from="equip" sha="cad989bc" -->
  <!--@exalt Object id="Blood Coated Dirk Proc" type="0xA53C" from="equip" sha="46ce56db" -->
  <!--@exalt Object id="2HNecroST1" type="0xA53F" from="equip" sha="58f8790d" -->
  <!--@exalt Object id="2HNecroST2ProcA" type="0xA542" from="equip" sha="5b06fce9" -->
  <!--@exalt Object id="2HNecroST2ProcB" type="0xA543" from="equip" sha="6fd1bb6d" -->
  <!--@exalt Object id="Ceremonial Wand Proc" type="0xA54B" from="equip" sha="786ef37e" -->
  <!--@exalt Object id="2HKnightST1" type="0xA54D" from="equip" sha="f8620567" -->
  <!--@exalt Object id="3OArcherST1" type="0xA605" from="equip" sha="588a6b8a" -->
  <!--@exalt Object id="RMysticST1" type="0xA976" from="equip" sha="efbbd837" -->
  <!--@exalt Object id="Squidver" type="0xadce" from="equip_design" sha="13a8609f" -->
  <!--@exalt Object id="Ray Proc Shiny" type="0xaf46" from="equip" sha="0b49ffa8" -->
  <!--@exalt Object id="The Triangle" type="0xaf74" from="equip" sha="8591dff8" -->
  <!--@exalt Object id="PriestST0 Proc A" type="0xb4e1" from="equip" sha="5a5382bb" -->
  <!--@exalt Object id="PriestST0 Proc B" type="0xb4e2" from="equip" sha="70158419" -->
  <Object id="3BardST1" type="0xB801">
      <Class>Equipment</Class>
      <DisplayId>Sacred Lute</DisplayId>
      <Item />
      <Texture>
        <File>d2LofiObjEmbed</File>
        <Index>1826</Index>
      </Texture>
      <SlotType>28</SlotType>
      <ActivateOnEquip amount="5" stat="ATT">IncrementStat</ActivateOnEquip>
      <Description>This ancient totem pulses with the echoes of long-departed guardians. When summoned, it channels ancestral wrath through blessed flame.</Description>
      <ExtraTooltipData>
        <EffectInfo description="Spawn a 3000HP totem for 12 seconds unless it's destroyed that taunts nearby enemies, deals 100 damage to enemies within 5 sqrs every 3 seconds and buffs projectile speed, and lifetime." name="Regular Totem" />
        <EffectInfo description="Combined with the Ritualistic Pa'u or Tiki Pendant, the totem grows larger in size, has 4500HP, deals 200 damage to enemies within 5 sqrs every 3 seconds and increases projectile speed and lifetime slightly more." name="Upgraded Totem" />
        <EffectInfo description="Combined with the Ritualistic Pa'u and Tiki Pendant, the totem grows larger in size, has 6000HP, deals 300 damage to enemies within 5 sqrs every 3 seconds and increases projectile speed and lifetime even more." name="Ascendant Totem" />
        <EffectInfo name="Party Effect" description="Within 4 sqrs Inspired for 4 seconds." />
      </ExtraTooltipData>
      <Sound>spell/fire_spray</Sound>
      <OnPlayerAbilityActivate proc="1.0" targetMouse="true" cooldown="12" mustNotWearOR="0xB802;0xB803" objectId="Totem" throwTime="0" color="0x2e8212">ObjectToss</OnPlayerAbilityActivate>
      <OnPlayerAbilityActivate proc="1.0" targetMouse="true" cooldown="12" mustWear="0xB802" mustNotWearOR="0xB803" objectId="Totem A" throwTime="0" color="0xb84818">ObjectToss</OnPlayerAbilityActivate>
      <OnPlayerAbilityActivate proc="1.0" targetMouse="true" cooldown="12" mustWear="0xB803" mustNotWearOR="0xB802" objectId="Totem A" throwTime="0" color="0xb84818">ObjectToss</OnPlayerAbilityActivate>
      <OnPlayerAbilityActivate proc="1.0" targetMouse="true" cooldown="12" mustWear="0xB802;0xB803" objectId="Totem B" throwTime="0" color="0x811aad">ObjectToss</OnPlayerAbilityActivate>
      <Activate cooldown="12" radius="4" duration="4" speedBoost="1.25" lifeBoost="1" targeted="false">BoostRange</Activate>
      <Activate cooldown="12" range="4" duration="4" stat="VIT" amount="15" channel="statConsumables">StatBoostAura</Activate>
      <Cooldown>12</Cooldown>
      <Usable />
      <BagType>8</BagType>
      <MpCost>120</MpCost>
      <Soulbound />
      <XPBonus>7</XPBonus>
      <Labels>EQUIPMENT,ABILITY,LUTE,ST,TAB_ST,ST_ABILITY,STGEN_1,POWERTIER_A,XPBONUS,MPCOST</Labels>
      </Object>
  <!--@exalt Object id="Rectangular Prism" type="0xbb4b" from="equip" sha="4310bdb3" -->
  <!--@exalt Object id="Obsidian Lyre" type="0xbb7e" from="equip" sha="7f97b213" -->
  <!--@exalt Object id="Arsenal Proc A" type="0xbbcb" from="equip" sha="8ac19cbd" -->
  <!--@exalt Object id="Kaiju Skull" type="0xbc01" from="equip" sha="cca56460" -->
  <!--@exalt Object id="Arsenal Proc B" type="0xbc0a" from="equip" sha="b88fde00" -->
  <!--@exalt Object id="Wrathful Conduit" type="0xbc0b" from="equip" sha="5844385f" -->
  <!--@exalt Object id="Big Berdtha" type="0xbc0c" from="equip" sha="ff542d2b" -->
  <!--@exalt Object id="Scary Stories" type="0xbc0e" from="equip" sha="b528dde2" -->
  <!--@exalt Object id="Skeletal Sigilpede" type="0xbc10" from="equip" sha="6163d2e9" -->
  <!--@exalt Object id="Ray Proc" type="0xbc15" from="equip" sha="b0e84eeb" -->
  <!--@exalt Object id="2DruidST1" type="0xbc47" from="equip" sha="104ffbc8" -->
  <!--@exalt Object id="3DruidST1" type="0xbebf" from="equip" sha="10f6013f" -->
  <!--@exalt Object id="3DruidST1 Proc 1" type="0xbec3" from="equip" sha="b43088eb" -->
  <!--@exalt Object id="3DruidST1 Proc 2" type="0xbec4" from="equip" sha="a7f53b4c" -->
  <Object id="Teratoma" type="0xbefa">
      <Class>Equipment</Class>
      <Item />
      <Texture>
        <File>memoriesObjects8x8</File>
        <Index>18</Index>
      </Texture>
      <SlotType>21</SlotType>
      <Description>A living mass of teeth and eyes that seeks to prolong its user's suffering.</Description>
      <ExtraTooltipData>
        <EffectInfo description="Apply 1 Hex stacking up to 100" name="On enemy hit" />
        <EffectInfo description="Take 7% less damage for 5 seconds. Take an extra 7% less per 25 stacks." name="Consume Hex on an enemy" />
        <EffectInfo description="100" name="HP Cost" />
      </ExtraTooltipData>
      <Usable />
      <BagType>8</BagType>
      <MpCost>0</MpCost>
      <OnEnemyHitActivate ignoreOnTooltip="true" proc="1" cooldown="0" effect="Hex" duration="3">ApplyCondition</OnEnemyHitActivate>
      <Activate radius="4.5" baseDamage="500" stackDamage="10" stackMultiplier="0.01" scalingStat="MAXHP" statModScalingMin="700" statModBaseDamage="1" statModStackDamage="0.01" statModRadius="0">DetonateHex</Activate>
      <Activate ignoreOnTooltip="true" radius="3.5" color="0xa10020" wisMin="50">EffectBlast</Activate>
      <Activate ignoreOnTooltip="true" radius="2.5" color="0x000000" collapseEffect="true" wisMin="50">EffectBlast</Activate>
      <OnPlayerAbilityActivate proc="1" color="-1" hpCost="100" hpRequired="1">ObjectToss</OnPlayerAbilityActivate>
      <OnDetonateHexActivate duration="5" mult="0.93" type="self" ignoreOnTooltip="true" minHex="1" maxHex="24" proc="1" cooldown="0.4">DamageMultAura</OnDetonateHexActivate>
      <OnDetonateHexActivate duration="5" mult="0.86" type="self" ignoreOnTooltip="true" minHex="25" maxHex="49" proc="1" cooldown="0.4">DamageMultAura</OnDetonateHexActivate>
      <OnDetonateHexActivate duration="5" mult="0.79" type="self" ignoreOnTooltip="true" minHex="50" maxHex="74" proc="1" cooldown="0.4">DamageMultAura</OnDetonateHexActivate>
      <OnDetonateHexActivate duration="5" mult="0.72" type="self" ignoreOnTooltip="true" minHex="75" maxHex="99" proc="1" cooldown="0.4">DamageMultAura</OnDetonateHexActivate>
      <OnDetonateHexActivate duration="5" mult="0.65" type="self" ignoreOnTooltip="true" minHex="100" maxHex="100" proc="1" cooldown="0.4">DamageMultAura</OnDetonateHexActivate>
      <XPBonus>6</XPBonus>
      <Labels>EQUIPMENT,ABILITY,ORB,UT,TAB_UT,POWERTIER_A,XPBONUS,COOLDOWN,STATMOD</Labels>
      </Object>
  <!--@exalt Object id="Trick Scepter ADMIN" type="0xc184" from="equip" sha="5e1769dd" -->
  <!--@exalt Object id="Kogbold Cower Shield" type="0xc21a" from="equip" sha="e4d4ff4e" -->
  <!--@exalt Object id="Cower Shield Shots" type="0xc21b" from="equip" sha="9e3573dd" -->
  <!--@exalt Object id="Scepter of Rust" type="0xc21d" from="equip" sha="0fd040f0" -->
  <!--@exalt Object id="Brain Cube" type="0xc21e" from="equip" sha="1fa3a5cb" -->
  <!--@exalt Object id="Kogbold Multitool Sweep Proj" type="0xc480" from="equip" sha="24e0a697" -->
  <!--@exalt Object id="Kogbold Multitool Strike Proj" type="0xc482" from="equip" sha="b794d966" -->
  <!--@exalt Object id="Kogbold Multitool" type="0xc483" from="equip" sha="d6cb5e80" -->
  <!--@exalt Object id="3ArcherST1" type="0xc67e" from="equip" sha="6b892970" -->
  <!--@exalt Object id="3WizardST1" type="0xc682" from="equip" sha="325c17d7" -->
  <!--@exalt Object id="Onhit Nova 1 Projectiles" type="0xc898" from="equip" sha="98aaafab" -->
  <!--@exalt Object id="Onhit Fan 1 Projectiles" type="0xc89b" from="equip" sha="fc79465f" -->
  <!--@exalt Object id="Onhit Sniper 1 Projectiles" type="0xc89e" from="equip" sha="c03c6ca7" -->
  <!--@exalt Object id="Helm of the Juggernaut Shiny" type="0xC9DB" from="equip" sha="2c49b8d7" -->
  <!--@exalt Object id="Skull of Endless Torment Shiny" type="0xC9DC" from="equip" sha="babe9f6a" -->
  <!--@exalt Object id="Quiver of the Shadows Shiny" type="0xC9DF" from="equip" sha="69ae017a" -->
  <!--@exalt Object id="Amber Encrusted Helmet Shiny" type="0xC9E0" from="equip" sha="02ca224e" -->
  <!--@exalt Object id="Helm of the Juggernaut Shiny - Midas" type="0xCA22" from="equip" sha="c101c11b" -->
  <!--@exalt Object id="HBardST1" type="0xCB41" from="equip" sha="103caa3d" -->
  <!--@exalt Object id="HNinjaST1" type="0xCB48" from="equip" sha="5421a0f7" -->
  <!--@exalt Object id="Rose Thorns Engraving Projectiles" type="0xCC57" from="equip" sha="964d9d28" -->
  <!--@exalt Object id="Retro Cloak of the Planewalker" type="0xcfc3" from="equip" sha="d87b3318" -->
  <!--@exalt Object id="Retro Skull of Endless Torment" type="0xcfc7" from="equip" sha="f4339a64" -->
  <!--@exalt Object id="Mace of the Pumpkin Effigy Shiny" type="0xCFDF" from="equip" sha="e81d09f4" -->
  <!--@exalt Object id="Skull of Restless Souls Shiny" type="0xCFE1" from="equip" sha="054e9439" -->
  <!--@exalt Object id="Doom's Emblem Shiny" type="0xCFE2" from="equip" sha="377d8d91" -->
  <!--@exalt Object id="Cavalry Lance Shiny" type="0xCFE3" from="equip" sha="e733db5e" -->
  <!--@exalt Object id="Cloak of the Deep Shiny" type="0xCFE4" from="equip" sha="07af277a" -->
  <!--@exalt Object id="Evolutionary Records Shiny" type="0xCFE5" from="equip" sha="20671ae2" -->
  <!--@exalt Object id="Pollen Incendiary Shiny" type="0xCFE6" from="equip" sha="9be9db90" -->
  <!--@exalt Object id="Runes of Knowledge Shiny" type="0xCFE8" from="equip" sha="34580471" -->
  <!--@exalt Object id="Tester Wooden Shield" type="0xCFEF" from="equip" sha="43858593" -->
  <!--@exalt Object id="Tester Magic Quiver" type="0xCFF0" from="equip" sha="841bb076" -->
  <!--@exalt Object id="Novice's Lute" type="0xcff1" from="equip" sha="0dd84aa0" -->
  <!--@exalt Object id="Oakwood Lute" type="0xcff2" from="equip" sha="2a137b92" -->
  <!--@exalt Object id="Iron Lute" type="0xcff3" from="equip" sha="9a777119" -->
  <!--@exalt Object id="Silver Lute" type="0xcff4" from="equip" sha="76905bad" -->
  <!--@exalt Object id="Battle Lute" type="0xcff5" from="equip" sha="4ab76638" -->
  <!--@exalt Object id="Regal Lute" type="0xcff6" from="equip" sha="73b46643" -->
  <!--@exalt Object id="Skyward Lute" type="0xcff7" from="equip" sha="f7493bab" -->
  <!--@exalt Object id="Nebular Lute" type="0xcff8" from="equip" sha="c1f03b3d" -->
  <!--@exalt Object id="Nether Lute" type="0xcffc" from="equip" sha="f5ecab6a" -->
  <!--@exalt Object id="Legacy Coral Venom Trap" type="0xd243" from="equip_design" sha="49d67905" -->
  <!--@exalt Object id="Legacy Coral Venom Trap Shiny" type="0xd248" from="equip_design" sha="5845ae75" -->
  <!--@exalt Object id="VoidPriestST1" type="0xd60e" from="equip" sha="911d4fcb" -->
  <!--@exalt Object id="Hydroflow Cloak" type="0xD670" from="equip" sha="7b8fd50d" -->
  <!--@exalt Object id="Hydroflow Cloak Proc" type="0xD672" from="equip" sha="faf923c6" -->
  <!--@exalt Object id="Hydroflow Quiver" type="0xD673" from="equip" sha="2d478ceb" -->
  <Object type="0xD675" id="Hydroflow Spell">
      <Class>Equipment</Class>
      <Item />
      <Texture xOffset="0" yOffset="2">
        <File>exaltLofiObj6</File>
        <Index>773</Index>
      </Texture>
      <SlotType>11</SlotType>
      <Description>An unorthodox scroll that calls forth a surge of extreme pressure water slicing clean through foes.</Description>
      <Sound>spell/magic_nova</Sound>
      <Projectile>
        <ObjectId>Hydroflow Spell Bolt</ObjectId>
        <Speed>160</Speed>
        <MinDamage>95</MinDamage>
        <MaxDamage>200</MaxDamage>
        <LifetimeMS>1000</LifetimeMS>
      </Projectile>
      <ActivateOnEquip stat="WIS" amount="6">IncrementStat</ActivateOnEquip>
      <ActivateOnEquip stat="MAXHP" amount="20">IncrementStat</ActivateOnEquip>
      <ActivateOnEquip stat="MAXMP" amount="20">IncrementStat</ActivateOnEquip>
      <Usable />
      <BagType>4</BagType>
      <MpCost>80</MpCost>
      <Activate numShots="16" scalingStat="WIS" statModScalingMin="42" statModDamage="2" statModNumShots="0.0667">BulletNova</Activate>
      <MaxProjSpawnDist>13</MaxProjSpawnDist>
      <Soulbound />
      <XPBonus>6</XPBonus>
      <Labels>EQUIPMENT,ABILITY,SPELL,UT,RESKIN,T6,T6_ABILITY,MPCOST,XPBONUS,HYDROFLOW</Labels>
      </Object>
  <Object type="0xD677" id="Hydroflow Tome">
      <Class>Equipment</Class>
      <Item />
      <Texture xOffset="2" yOffset="0">
        <File>exaltLofiObj6</File>
        <Index>789</Index>
      </Texture>
      <SlotType>4</SlotType>
      <Description>A holy tome whose scriptures call forth the soothing waves of the sea.</Description>
      <ActivateOnEquip stat="VIT" amount="6">IncrementStat</ActivateOnEquip>
      <ActivateOnEquip stat="MAXHP" amount="20">IncrementStat</ActivateOnEquip>
      <ActivateOnEquip stat="MAXMP" amount="20">IncrementStat</ActivateOnEquip>
      <Sound>spell/major_heal</Sound>
      <Activate amount="140" statModAmount="0.9900" scalingStat="WIS" statModScalingMin="70">Heal</Activate>
      <Activate amount="070" statModAmount="0.4950" range="7.2" statModRadius="0.050" effect="Healing" duration="4.4" color="0xFFFFCC" scalingStat="WIS" statModScalingMin="70" statModDuration="0">ConditionEffectAura</Activate>
      <Activate minDamage="640" maxDamage="640" statModDamage="7.20" activationCount="2" time="0.4" radius="2.5" statModActivationCount="0" statModRadius="0" scalingStat="WIS" statModScalingMin="70" color="0xFFFF00">DamageNova</Activate>
      <MpCost>180</MpCost>
      <Usable />
      <BagType>4</BagType>
      <XPBonus>6</XPBonus>
      <Soulbound />
      <Labels>EQUIPMENT,ABILITY,TOME,UT,RESKIN,T6,T6_ABILITY,MPCOST,XPBONUS,APPLY_STAT_EFF,HYDROFLOW</Labels>
      </Object>
  <!--@exalt Object id="Hydroflow Helm" type="0xD678" from="equip" sha="1749cd8a" -->
  <!--@exalt Object id="Hydroflow Shield" type="0xD679" from="equip" sha="b7c8ba69" -->
  <!--@exalt Object id="Hydroflow Seal" type="0xD67B" from="equip" sha="4fb41e5e" -->
  <!--@exalt Object id="Hydroflow Poison" type="0xD67C" from="equip" sha="242f7c1d" -->
  <!--@exalt Object id="Hydroflow Skull" type="0xD67D" from="equip" sha="46ad8b29" -->
  <!--@exalt Object id="Hydroflow Scepter" type="0xD67E" from="equip" sha="4053e1ce" -->
  <!--@exalt Object id="Hydroflow Star" type="0xD67F" from="equip" sha="5826b51f" -->
  <!--@exalt Object id="Hydroflow Wakizashi" type="0xD681" from="equip" sha="ba210944" -->
  <!--@exalt Object id="Hydroflow Sheath" type="0xD683" from="equip" sha="388dcec6" -->
  <!--@exalt Object id="Hydroflow Trap" type="0xD685" from="equip" sha="ae7051f4" -->
  <!--@exalt Object id="Hydroflow Singing Glass" type="0xD686" from="equip" sha="df56979f" -->
  <Object type="0xD687" id="Hydroflow Orb">
      <Class>Equipment</Class>
      <Item />
      <Texture>
        <File>exaltLofiObj6</File>
        <Index>774</Index>
      </Texture>
      <SlotType>21</SlotType>
      <Description>A seaglass orb mystics can use to ensnare their targets in an aquatic prison.</Description>
      <ExtraTooltipData>
        <EffectInfo description="Apply 1 Hex stacking up to 100" name="On enemy hit" />
        <EffectInfo description="Apply petrify for 3 seconds." name="Consume 25 Hex on an enemy" />
      </ExtraTooltipData>
      <Usable />
      <BagType>4</BagType>
      <MpCost>105</MpCost>
      <OnEnemyHitActivate ignoreOnTooltip="true" proc="1" cooldown="0" effect="Hex" duration="3">ApplyCondition</OnEnemyHitActivate>
      <Activate radius="3.5" baseDamage="550" stackDamage="15" stackMultiplier="0.01" scalingStat="WIS" statModScalingMin="50" statModBaseDamage="7" statModStackDamage="0.25" statModRadius="0.1">DetonateHex</Activate>
      <OnDetonateHexActivate ignoreOnTooltip="true" minHex="25" maxHex="100" proc="1" cooldown="0" effect="Petrify" duration="3">ApplyCondition</OnDetonateHexActivate>
      <Activate condDuration="3.5" wisPerDuration="20" condEffect="Curse" radius="3.5" color="0x3ea3f0" wisMin="50">EffectBlast</Activate>
      <Activate ignoreOnTooltip="true" radius="2.5" color="0x233778" collapseEffect="true" wisMin="50">EffectBlast</Activate>
      <ActivateOnEquip stat="DEX" amount="4">IncrementStat</ActivateOnEquip>
      <ActivateOnEquip stat="MAXHP" amount="20">IncrementStat</ActivateOnEquip>
      <ActivateOnEquip stat="MAXMP" amount="20">IncrementStat</ActivateOnEquip>
      <Soulbound />
      <XPBonus>6</XPBonus>
      <Labels>EQUIPMENT,ABILITY,ORB,STATMOD,UT,RESKIN,T6,T6_ABILITY,MPCOST,XPBONUS,CAUSE_STAT_EFF,HYDROFLOW</Labels>
      </Object>
  <!--@exalt Object id="Hydroflow Prism" type="0xD688" from="equip" sha="801b07a1" -->
  <!--@exalt Object id="Hydroflow Mace" type="0xD689" from="equip" sha="26f42672" -->
  <!--@exalt Object id="Hydroflow Sigil" type="0xD68B" from="equip" sha="31501db4" -->
  <!--@exalt Object id="Midnight Star Proc 80" type="0xD866" from="equipSubs" sha="11240aa1" -->
  <!--@exalt Object id="Midnight Star Proc 60" type="0xD867" from="equipSubs" sha="64f79b1e" -->
  <!--@exalt Object id="Midnight Star Proc 40" type="0xD868" from="equipSubs" sha="4194ebe8" -->
  <!--@exalt Object id="Midnight Star Proc 80 Shiny" type="0xD869" from="equipSubs" sha="0b40dfff" -->
  <!--@exalt Object id="Midnight Star Proc 60 Shiny" type="0xD86A" from="equipSubs" sha="45fd5d08" -->
  <!--@exalt Object id="Midnight Star Proc 40 Shiny" type="0xD86B" from="equipSubs" sha="6c0a58c8" -->
  <!--@exalt Object id="Igneous Starblossom" type="0xD871" from="equip" sha="97cca68f" -->
  <!--@exalt Object id="Combcutter Kunai Proc A" type="0xD874" from="equipSubs" sha="7bb0b42f" -->
  <!--@exalt Object id="Combcutter Kunai Proc B" type="0xD875" from="equipSubs" sha="c9ff73e7" -->
  <!--@exalt Object id="Combcutter Kunai" type="0xD876" from="equip" sha="4a66ecd2" -->
  <!--@exalt Object id="Titan's Heart" type="0xe07f" from="equip" sha="75364082" -->
  <!--@exalt Object id="2MysticST1a" type="0xe080" from="equip" sha="317086d0" -->
  <!--@exalt Object id="2MysticST1b" type="0xe081" from="equip" sha="de069edd" -->
  <!--@exalt Object id="2MysticST1c" type="0xe082" from="equip" sha="dd1bc654" -->
  <!--@exalt Object id="2MysticST1d" type="0xe083" from="equip" sha="cf466f2e" -->
  <!--@exalt Object id="HDruidST1" type="0xF98D" from="equip_lo" sha="699230f9" -->
  <!--@exalt Object id="RWMysticST1" type="0xFE21" from="equip_lo" sha="9949ba56" -->
  <!--@exalt Object id="3KnightST1" type="0xFF03" from="equip" sha="2767464b" -->
  <!--@exalt Object id="3SorcererST1" type="0xFF08" from="equip" sha="3ddf678b" -->
  <!--@exalt Object id="EH Hivemaster Helm Shiny" type="0xffe6" from="equip" sha="d8da705e" -->
  <!--@exalt Object id="Star of Enlightenment Shiny" type="0xffe9" from="equip" sha="dadb88b3" -->
  <!--@exalt Object id="Cloak of the Planewalker Shiny" type="0xffeb" from="equip" sha="5608df0c" -->
  <!--@exalt Object id="Tome of Purification Shiny" type="0xffee" from="equip" sha="72d6450a" -->
</Objects>
<!-- Last modified by raymond at 12:52 AM EST December 6th, 2026 -->
