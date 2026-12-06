<?xml version="1.0" encoding="utf-8"?>
<Objects>
  <Object type="0xc68" id="Loot Tier Potion">
    <Class>Equipment</Class>
    <Item />
    <Texture>
      <File>d3LofiObjEmbed</File>
      <Index>0x130</Index>
    </Texture>
    <SlotType>10</SlotType>
    <Description>A potion that boosts the tier level of dropped loot. Up to +3 tiers! Lasts 30 minutes.</Description>
    <Sound>use_potion</Sound>
    <ExtraTooltipData>
      <EffectInfo name="Duration" description="30 min" />
    </ExtraTooltipData>
    <Consumable />
    <Soulbound />
    <LTBoosted />
    <Activate acceleratorId="LOOTTIERPOTION" duration="30" mult="0" display="Loot tier up to +3 (30 min)">StartAccelerator</Activate>
    <Timer>1800</Timer>
    <BagType>7</BagType>
    <feedPower>150</feedPower>
    <Track />
    <Potion />
    <Labels>EQUIPMENT,CONSUMABLE,UT</Labels>
  </Object>
  <Object type="0xc69" id="Loot Drop Potion">
    <Class>Equipment</Class>
    <Item />
    <Texture>
      <File>d3LofiObjEmbed</File>
      <Index>0x131</Index>
    </Texture>
    <SlotType>10</SlotType>
    <Description>A potion that causes enemies to drop more loot! Lasts 30 minutes.</Description>
    <ExtraTooltipData>
      <EffectInfo name="Duration" description="30 min" />
    </ExtraTooltipData>
    <Sound>use_potion</Sound>
    <Consumable />
    <Soulbound />
    <LDBoosted />
    <Activate acceleratorId="LOOTDROPPOTION" duration="30" mult="0.5" display="More loot drops (30 min)">StartAccelerator</Activate>
    <Timer>1800</Timer>
    <BagType>7</BagType>
    <feedPower>150</feedPower>
    <Track />
    <Potion />
    <Labels>EQUIPMENT,CONSUMABLE,UT</Labels>
  </Object>
  <!--@exalt Object id="Lucky Clover" type="0xcc2" from="equip" sha="f8911a44" -->
  <!--@exalt Object id="Quest Chest Item" type="0xd8c" from="equip" sha="e26d291e" -->
  <!--@exalt Object id="Standard Quest Chest" type="0x0d8d" from="objects" sha="407c0410" -->
  <!--@exalt Object id="Epic Quest Chest Item" type="0xd8e" from="equip" sha="6bdb516a" -->
  <!--@exalt Object id="Mighty Quest Chest" type="0x0d8f" from="objects" sha="382358ae" -->
  <!--@exalt Object id="Citadel Epic Quest Chest" type="0x1495" from="objects" sha="d7d7ffc7" -->
  <!--@exalt Object id="Citadel Quest Chest Item" type="0x1496" from="equip" sha="bfb84f86" -->
  <!--@exalt Object id="Quest Rewards" type="0x1754" from="objects" sha="face59a2" -->
  <!--@exalt Object id="Quest Rewards Inv Object" type="0x1755" from="objects" sha="b421f807" -->
  <!--@exalt Object id="Daily Login Rewards" type="0x175A" from="objects" sha="e2dc8320" -->
  <!--@exalt Object id="Daily Login Rewards Inv Object" type="0x175B" from="objects" sha="8ca759d8" -->
  <!--@exalt Object id="Mark of the Marble Colossus" type="0x17f7" from="equip" sha="5564574a" -->
  <!--@exalt Object id="Mark of the Void Entity" type="0x17f8" from="equip" sha="4679af95" -->
  <!--@exalt Object id="Mark of Malus" type="0x17f9" from="equip" sha="4902c8c8" -->
  <!--@exalt Object id="Mark of the Effigy" type="0x17fa" from="equip" sha="8484e4b6" -->
  <!--@exalt Object id="Mark of Mama Megamoth" type="0x17fc" from="equip" sha="6310820a" -->
  <!--@exalt Object id="Mark of Arachna" type="0x17fd" from="equip" sha="e8a752e5" -->
  <!--@exalt Object id="Mark of the Queen Bee" type="0x17fe" from="equip" sha="e04439c0" -->
  <!--@exalt Object id="Mark of Mixcoatl" type="0x17ff" from="equip" sha="8d8e223d" -->
  <!--@exalt Object id="Mark of the Fountain Spirit" type="0x1e1a" from="equip" sha="57dc9607" -->
  <!--@exalt Object id="Mark of the Archivist" type="0x1e1c" from="equip" sha="c3be0fec" -->
  <!--@exalt Object id="Mark of Septavius" type="0x1e26" from="equip" sha="7601e864" -->
  <!--@exalt Object id="Mark of Malphas" type="0x1e27" from="equip" sha="98c2b2ec" -->
  <!--@exalt Object id="Mark of Gulpord" type="0x1e28" from="equip" sha="5d8b9d33" -->
  <!--@exalt Object id="Mark of Dr Terrible" type="0x1e29" from="equip" sha="f5d9e876" -->
  <!--@exalt Object id="Mark of the Puppet Master" type="0x1e2a" from="equip" sha="907d69fc" -->
  <!--@exalt Object id="Mark of Skuld" type="0x1e2b" from="equip" sha="ab73512f" -->
  <!--@exalt Object id="Mark of Ruthven" type="0x1e2c" from="equip" sha="aa296453" -->
  <!--@exalt Object id="Mark of Daichi" type="0x1e2d" from="equip" sha="70b4f355" -->
  <!--@exalt Object id="Mark of Esben" type="0x1e2e" from="equip" sha="278a9750" -->
  <!--@exalt Object id="Mark of Limon" type="0x1e2f" from="equip" sha="e570afc4" -->
  <!--@exalt Object id="Mark of Thessal" type="0x1e30" from="equip" sha="82c294f4" -->
  <!--@exalt Object id="Mark of Geb" type="0x1e31" from="equip" sha="68a1b646" -->
  <!--@exalt Object id="Mark of Oryx" type="0x1e32" from="equip" sha="eafd8284" -->
  <!--@exalt Object id="Mark of Janus" type="0x1e33" from="equip" sha="65a946bc" -->
  <!--@exalt Object id="Mark of the Wyvern" type="0x1e34" from="equip" sha="0ab496b5" -->
  <!--@exalt Object id="Mark of the Forgotten King" type="0x1e35" from="equip" sha="fde4cd81" -->
  <!--@exalt Object id="Mark of Shaitan" type="0x1e36" from="equip" sha="fd688a93" -->
  <!--@exalt Object id="Mark of Bilgewater" type="0x1e37" from="equip" sha="5a43cad7" -->
  <!--@exalt Object id="Mark of the Megamoth" type="0x1e38" from="equip" sha="b7ddfdec" -->
  <!--@exalt Object id="Mark of the Killer Bee Queen" type="0x1e39" from="equip" sha="03ee0b5f" -->
  <!--@exalt Object id="Mark of the Son of Arachna" type="0x1e3a" from="equip" sha="315c3c78" -->
  <!--@exalt Object id="Mark of Stheno" type="0x1e3b" from="equip" sha="617a7592" -->
  <!--@exalt Object id="Mark of Davy Jones" type="0x1e3c" from="equip" sha="1a41663e" -->
  <!--@exalt Object id="Mark of Parasitic Horrors" type="0x1e3d" from="equip" sha="87ea942b" -->
  <!--@exalt Object id="Beginner Quest Chest" type="0x22f2" from="objects" sha="c4f8a0bb" -->
  <!--@exalt Object id="Honeyed Epic Quest Chest" type="0x22f3" from="objects" sha="72fa83c9" -->
  <!--@exalt Object id="Beginner Quest Chest Item" type="0x22f4" from="equip" sha="2958bd70" -->
  <!--@exalt Object id="Honeyed Quest Chest Item" type="0x22f5" from="equip" sha="a087fa4d" -->
  <!--@exalt Object id="Marble Quest Chest Item" type="0x22f7" from="equip" sha="d44c9987" -->
  <!--@exalt Object id="Cultish Quest Chest Item" type="0x22f8" from="equip" sha="7f2830f1" -->
  <!--@exalt Object id="Voided Quest Chest Item" type="0x22f9" from="equip" sha="3ac0c62e" -->
  <!--@exalt Object id="Crystallized Quest Chest Item" type="0x22fa" from="equip" sha="a5273484" -->
  <!--@exalt Object id="Marble Epic Quest Chest" type="0x22fb" from="objects" sha="c62d4fd0" -->
  <!--@exalt Object id="Cultish Epic Quest Chest" type="0x22fc" from="objects" sha="03db44a2" -->
  <!--@exalt Object id="Voided Epic Quest Chest" type="0x22fd" from="objects" sha="700a948f" -->
  <!--@exalt Object id="Crystallized Epic Quest Chest" type="0x22ff" from="objects" sha="0c2bcbae" -->
  <Object type="0x2726" id="Sword Rune">
    <Class>Equipment</Class>
    <Item />
    <Texture>
      <File>oryxHordeObjects8x8</File>
      <Index>0x8c</Index>
    </Texture>
    <SlotType>10</SlotType>
    <Description>A wicked rune of Oryx's sword, held by the fiercest monsters in the realm known to cut down heroes without discretion.</Description>
    <ExtraTooltipData>
      <EffectInfo name="Usage" description="Activates the Sword Monument, one of three monuments needed to reach Oryx's Sanctuary." />
      <EffectInfo description="" />
      <EffectInfo name="Restoration" description="Upon deactivation of the Sword Monument, this item will be dropped on the ground." />
    </ExtraTooltipData>
    <Sound>use_key</Sound>
    <Treasure />
    <Consumable />
      -
      <BagType>4</BagType><feedPower>750</feedPower><Soulbound /><Activate color="-1" retainItem="true" newId="Sanctuary Sword Monument Active" onlyInArea="Wine Cellar" radius="25" targetId="Sanctuary Sword Monument" customString="The Sword Monument has been activated">ChangeObject</Activate><Track /><UniqueID /><Labels>EQUIPMENT,CONSUMABLE,UT</Labels></Object>
  <!--@exalt Object id="Shield Rune" type="0x2727" from="equip" sha="a35d5eed" -->
  <!--@exalt Object id="Helmet Rune" type="0x2728" from="equip" sha="9ee009ed" -->
  <!--@exalt Object id="Royal Quest Chest Item" type="0x3974" from="equip" sha="6d05381f" -->
  <!--@exalt Object id="Royal Epic Quest Chest" type="0x3975" from="objects" sha="991bc284" -->
  <!--@exalt Object id="Mark of the Tesseract Goddess" type="0x4231" from="equip" sha="c6b3f3dc" -->
  <!--@exalt Object id="Advanced Mark of the Killer Bee Queen" type="0x44a3" from="equip" sha="31aeb33c" -->
  <!--@exalt Object id="Mark of the Barkeep" type="0x44af" from="equip" sha="870b495e" -->
  <!--@exalt Object id="Moonlit Quest Chest Item" type="0x5004" from="equip" sha="e31b9e61" -->
  <!--@exalt Object id="Moonlit Epic Quest Chest" type="0x5005" from="objects" sha="833b9a17" -->
  <!--@exalt Object id="Mark of Moonlight" type="0x50b1" from="equip" sha="489b21ba" -->
  <!--@exalt Object id="Spectral Quest Chest Item" type="0x5cf9" from="equip" sha="41bbcf1d" -->
  <!--@exalt Object id="Spectral Epic Quest Chest" type="0x5cfa" from="objects" sha="50eb343c" -->
  <!--@exalt Object id="Mark of the Soulwarden" type="0x5da0" from="equip" sha="5642b195" -->
  <!--@exalt Object id="Mark of the Wetlands" type="0x65ca" from="equip" sha="928c9c86" -->
  <!--@exalt Object id="Mark of the Crystal Entity" type="0x65ed" from="equip" sha="c56c1ec3" -->
  <!--@exalt Object id="Mark of the Sandstone Titan" type="0x70d0" from="equip" sha="d2b5277a" -->
  <!--@exalt Object id="Mark of the Advanced Control Core" type="0x7998" from="equip" sha="d6d8ba84" -->
  <!--@exalt Object id="Mark of the Exalted God" type="0xac1e" from="equip" sha="dca8b40c" -->
  <!--@exalt Object id="Mark of the Control Core" type="0xc140" from="equip" sha="5305b288" -->
  <!--@exalt Object id="Steampunk Quest Chest Item" type="0xc180" from="equip" sha="c9d40a8d" -->
  <!--@exalt Object id="Steampunk Epic Quest Chest" type="0xc181" from="objects" sha="beaffc43" -->
</Objects>
<!-- Last modified by raymond at 12:52 AM EST December 6th, 2026 -->
