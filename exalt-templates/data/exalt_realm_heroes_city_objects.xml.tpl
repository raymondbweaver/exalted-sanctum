<Objects>
  <!--@exalt Object id="Graverobber Digger" type="0x426b" from="heroes" sha="2d4a1700" -->
  <Object id="Graverobber Lantern Holder" type="0x426c">
      <DisplayId>Lantern Holder</DisplayId>
      <Enemy />
      <Class>Character</Class>
      <Group>New Graverobber Guild</Group>
      <AnimatedTexture>
        <File>Rookie_16x16</File>
        <Index>45</Index>
      </AnimatedTexture>
      <Color>0xD50065</Color>
      <MinimapIcon piece="Miniboss" />
      <HitSound>monster/undead_dwarves_hit</HitSound>
      <DeathSound>monster/undead_dwarves_death</DeathSound>
      <CustomHitbox x="0" y="0" scale="2.0" />
      <Size>140</Size>
      <ShadowColor>0xFFD952</ShadowColor>
      <ShadowSize>150</ShadowSize>
      <MaxHitPoints>16000</MaxHitPoints>
      <Defense>10</Defense>
      <Exp>2500</Exp>
      <BXP>12500</BXP>
      <RealmScore biome="DeadChurch">500</RealmScore>
      <TrackLoot />
      <StasisImmune />
      <Hero />
      <Quest />
      <Projectile id="0">
        <ObjectId>Fire Morning Star</ObjectId>
        <Damage>60</Damage>
        <Speed>45</Speed>
        <Size>90</Size>
        <LifetimeMS>2000</LifetimeMS>
        <ArmorPiercing />
        <Amplitude>.6</Amplitude>
        <Frequency>3</Frequency>
        <PassesCover />
      </Projectile>
      <SoulboundDust threshold="0.002" prob="1" dustMin="3" dustMax="10" seasonalBonus="0.15">greenDust</SoulboundDust>
    </Object>
  <!--@exalt Object id="Graverobber Lookout" type="0x426d" from="heroes" sha="7922c3fd" -->
  <!--@exalt Object id="Graverobber Anchor" type="0x426e" from="heroes" sha="e1febc0f" -->
  <!--@exalt Object id="Death Knight" type="0xac84" from="heroes" sha="9a861127" -->
  <!--@exalt Object id="AI Alien Reactor Dead" type="0xdb62" from="alienInvasionObjects" sha="9dbe360a" -->
  <!--@exalt Object id="AI Alien Soldier" type="0xb320" from="alienInvasionObjects" sha="cc17efa5" -->
  <!--@exalt Object id="AI Alien Caster" type="0xb321" from="alienInvasionObjects" sha="bb5276c8" -->
  <!--@exalt Object id="AI Alien Elite" type="0xb322" from="alienInvasionObjects" sha="5b3c0ab3" -->
  <Object type="0xdc15" id="AI Alien Reactor Adept">
      <DisplayId>Alien Reactor</DisplayId>
      <Enemy />
      <Class>Character</Class>
      <Texture>
        <File>UGCSetpieceObjects16x16</File>
        <Index>80</Index>
      </Texture>
      <HitSound>monster/rocks_hit</HitSound>
      <DeathSound>monster/rocks_death</DeathSound>
      <Z>0.25</Z>
      <Size>120</Size>
      <ShadowSize>100</ShadowSize>
      <MaxHitPoints>25000</MaxHitPoints>
      <CustomHitbox x="0" y="0" scale="2.0" />
      <Defense>25</Defense>
      <Quest />
      <Level>20</Level>
      <Exp>2500</Exp>
      <BXP>12500</BXP>
      <RealmScore>250</RealmScore>
      <TrackLoot />
      <Projectile id="0">
        <ObjectId>AI Malogia Znorgian Shot</ObjectId>
        <Damage>80</Damage>
        <Speed>50</Speed>
        <LifetimeMS>3500</LifetimeMS>
        <Size>120</Size>
        <MultiHit />
      </Projectile>
      <KillStat stat="ConstructKills" />
      <Labels>ENEMY,CONSTRUCT,QUEST</Labels>
    </Object>
  <Object type="0xdc16" id="AI Alien Reactor Veteran">
      <DisplayId>Alien Reactor</DisplayId>
      <Enemy />
      <Class>Character</Class>
      <Texture>
        <File>UGCSetpieceObjects16x16</File>
        <Index>80</Index>
      </Texture>
      <HitSound>monster/rocks_hit</HitSound>
      <DeathSound>monster/rocks_death</DeathSound>
      <Z>0.25</Z>
      <Size>120</Size>
      <ShadowSize>100</ShadowSize>
      <MaxHitPoints>50000</MaxHitPoints>
      <CustomHitbox x="0" y="0" scale="2.0" />
      <Defense>40</Defense>
      <Quest />
      <Level>20</Level>
      <Exp>6000</Exp>
      <BXP>30000</BXP>
      <RealmScore>500</RealmScore>
      <TrackLoot />
      <Projectile id="0">
        <ObjectId>AI Malogia Znorgian Shot</ObjectId>
        <Damage>120</Damage>
        <Speed>70</Speed>
        <LifetimeMS>3000</LifetimeMS>
        <Size>120</Size>
        <MultiHit />
      </Projectile>
      <KillStat stat="ConstructKills" />
      <Labels>ENEMY,CONSTRUCT,QUEST</Labels>
    </Object>
  <Object type="0xdbdb" id="AI Reactor Indicator Adept">
      <Class>Character</Class>
      <Texture>
        <File>UGCSetpieceObjects16x16</File>
        <Index>80</Index>
      </Texture>
      <Size>-1</Size>
      <Color>0xD50065</Color>
      <MinimapIcon piece="UFO" />
    </Object>
  <Object type="0xdbdc" id="AI Reactor Indicator Veteran">
      <Class>Character</Class>
      <Texture>
        <File>UGCSetpieceObjects16x16</File>
        <Index>80</Index>
      </Texture>
      <Size>-1</Size>
      <Color>0xD50065</Color>
      <MinimapIcon piece="UFO" />
    </Object>
  <Object type="0xb2d1" id="AI Malogia Wormhole Generator">
    <Class>Character</Class>
    <Enemy />
    <Invincible />
    <AlwaysPositiveHealth />
    <Texture>
      <File>alienInvasionObjects16x16</File>
      <Index>100</Index>
    </Texture>
    <Size>-1</Size>
    <Color>0xD96750</Color>
    <MinimapIcon piece="UFO" />
    <KillStat stat="StructureKills" />
    <Labels>ENEMY</Labels>
  </Object>
  <Object type="0xb2d2" id="AI Untaris Wormhole Generator">
    <Class>Character</Class>
    <Enemy />
    <Invincible />
    <AlwaysPositiveHealth />
    <Texture>
      <File>alienInvasionObjects16x16</File>
      <Index>104</Index>
    </Texture>
    <Size>-1</Size>
    <Color>0x4CA3CF</Color>
    <MinimapIcon piece="UFO" />
    <KillStat stat="StructureKills" />
    <Labels>ENEMY</Labels>
  </Object>
  <Object type="0xb2d3" id="AI Forax Wormhole Generator">
    <Class>Character</Class>
    <Enemy />
    <Invincible />
    <AlwaysPositiveHealth />
    <Texture>
      <File>alienInvasionObjects16x16</File>
      <Index>112</Index>
    </Texture>
    <Size>-1</Size>
    <Color>0x52D820</Color>
    <MinimapIcon piece="UFO" />
    <KillStat stat="StructureKills" />
    <Labels>ENEMY</Labels>
  </Object>
  <Object type="0xb2d4" id="AI Katalund Wormhole Generator">
    <Class>Character</Class>
    <Enemy />
    <Invincible />
    <AlwaysPositiveHealth />
    <Texture>
      <File>alienInvasionObjects16x16</File>
      <Index>108</Index>
    </Texture>
    <Size>-1</Size>
    <Color>0xFFFF7A</Color>
    <MinimapIcon piece="UFO" />
    <KillStat stat="StructureKills" />
    <Labels>ENEMY</Labels>
  </Object>
  <!--@exalt Object id="AI Alien Destroyed Props Big" type="0xdbef" from="alienInvasionObjects" sha="f6d212a4" -->
  <!--@exalt Object id="AI Alien Ashen Tree Big" type="0xdbf0" from="alienInvasionObjects" sha="6d8ee34b" -->
  <!--@exalt Object id="AI Alien Destroyed Props Small" type="0xdbf1" from="alienInvasionObjects" sha="21170e83" -->
  <!--@exalt Object id="AI Alien Rocks Small" type="0xdbf2" from="alienInvasionObjects" sha="fd231b33" -->
  <!--@exalt Object id="AI Alien Ashen Tree Small" type="0xdbf3" from="alienInvasionObjects" sha="2b94a931" -->
  <!--@exalt Object id="AI Alien Ashen Stump Small" type="0xdbf4" from="alienInvasionObjects" sha="f6c05bea" -->
  <!--@exalt Object id="New Candy Gnome" type="0x09A6" from="candyLand" sha="799b5596" -->
</Objects>
<!-- Last modified by raymond at 7:52 PM EST December 23rd, 2026 -->
