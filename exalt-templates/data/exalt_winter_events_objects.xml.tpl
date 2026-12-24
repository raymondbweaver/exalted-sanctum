<Objects>
  <!--@exalt Object id="FR Boss Shard" type="0x183c" from="permaFrostLord" sha="a9ed1f4a" -->
  <!--@exalt Object id="FR Boss Flake" type="0x1864" from="permaFrostLord" sha="1f7aec6b" -->
  <!--@exalt Object id="FR Boss Big" type="0x18e1" from="permaFrostLord" sha="b4c14974" -->
  <!--@exalt Object id="FR God Wave" type="0x18f4" from="permaFrostLord" sha="f5630c33" -->
  <!--@exalt Object id="FR God" type="0x1fd6" from="permaFrostLord" sha="ccd94bbd" -->
  <Object type="0x1fee" id="FR Boss">
      <DisplayId>Permafrost Lord</DisplayId>
      <Enemy />
      <Encounter terrain="EternalFrost" aliveMax="1" />
      <Class>Character</Class>
      <AnimatedTexture>
        <File>d3Chars16x16rEmbed</File>
        <Index>35</Index>
      </AnimatedTexture>
      <DontFaceAttacks />
      <DontFaceMovement />
      <HitSound>monster/golems_hit</HitSound>
      <DeathSound>monster/rocks_death</DeathSound>
      <Size>140</Size>
      <MaxHitPoints>120000</MaxHitPoints>
      <Defense>40</Defense>
      <Exp>2000</Exp>
      <BXP>10000</BXP>
      <RealmScore>2000</RealmScore>
      <God />
      <TrackLoot />
      <Quest />
      <Level>20</Level>
      <StasisImmune />
      <StunImmune />
      <ParalyzeImmune />
      <PetrifyImmune />
      <Color>0x8F04A8</Color>
      <MinimapIcon piece="Boss" />
      <Projectile id="0">
        <ObjectId>Invisible</ObjectId>
        <Speed>0</Speed>
        <Damage>0</Damage>
        <LifetimeMS>0</LifetimeMS>
        <Size>0</Size>
      </Projectile>
      <Projectile id="1">
        <ObjectId>FR Boss Shard</ObjectId>
        <Size>120</Size>
        <Damage>160</Damage>
        <Speed>35</Speed>
        <LifetimeMS>1700</LifetimeMS>
        <Boomerang />
        <MultiHit />
      </Projectile>
      <Projectile id="2">
        <ObjectId>FR Boss Shard</ObjectId>
        <Size>120</Size>
        <Damage>160</Damage>
        <Speed>70</Speed>
        <LifetimeMS>1700</LifetimeMS>
        <Boomerang />
        <MultiHit />
      </Projectile>
      <Projectile id="3">
        <ObjectId>FR Boss Shard</ObjectId>
        <Size>120</Size>
        <Damage>160</Damage>
        <Speed>105</Speed>
        <LifetimeMS>1700</LifetimeMS>
        <Boomerang />
        <MultiHit />
      </Projectile>
      <Projectile id="4">
        <ObjectId>FR Boss Flake</ObjectId>
        <Size>90</Size>
        <Damage>120</Damage>
        <Speed>20</Speed>
        <LifetimeMS>2700</LifetimeMS>
        <Boomerang />
        <MultiHit />
        <Amplitude>1.8</Amplitude>
        <Frequency>1.0</Frequency>
        <PassesCover />
        <ConditionEffect duration="5">Weak</ConditionEffect>
      </Projectile>
      <Projectile id="5">
        <ObjectId>FR Boss Flake</ObjectId>
        <Size>90</Size>
        <Damage>120</Damage>
        <Speed>50</Speed>
        <LifetimeMS>2700</LifetimeMS>
        <Boomerang />
        <MultiHit />
        <Amplitude>2.0</Amplitude>
        <Frequency>1.0</Frequency>
        <PassesCover />
        <ConditionEffect duration="5">Weak</ConditionEffect>
      </Projectile>
      <Projectile id="6">
        <ObjectId>FR Boss Flake</ObjectId>
        <Size>90</Size>
        <Damage>120</Damage>
        <Speed>75</Speed>
        <LifetimeMS>2700</LifetimeMS>
        <Boomerang />
        <MultiHit />
        <Amplitude>2.2</Amplitude>
        <Frequency>1.0</Frequency>
        <PassesCover />
        <ConditionEffect duration="5">Weak</ConditionEffect>
      </Projectile>
      <Projectile id="7">
        <ObjectId>FR Boss Big</ObjectId>
        <Size>200</Size>
        <Damage>250</Damage>
        <Speed>50</Speed>
        <LifetimeMS>3000</LifetimeMS>
        <MultiHit />
        <PassesCover />
        <ConditionEffect duration="3">Slowed</ConditionEffect>
      </Projectile>
      <Projectile id="8">
        <ObjectId>FR Boss Ball</ObjectId>
        <Damage>130</Damage>
        <Speed>65</Speed>
        <LifetimeMS>2700</LifetimeMS>
        <Size>80</Size>
        <MultiHit />
      </Projectile>
      <HealthBarBoss radius="30" />
      <KillStat stat="ConstructKills" />
      <KillStat stat="GodKills" />
      <DamageBasedXP />
      <Labels>ENEMY,MINIBOSS,BOSSFIGHT,QUEST,STASISIMMUNE,TRACKLOOT,CONSTRUCT,GOD</Labels>
    </Object>
  <Object id="RSM Snowman Body Generator" type="0xb3fa">
    <Class>Character</Class>
    <AnimatedTexture>
      <File>exaltChars16x16rEncounters</File>
      <Index>136</Index>
    </AnimatedTexture>
    <Size>-1</Size>
    <Color>0xA2F3F5</Color>
    <Enemy />
    <Invincible />
    <Terrain>EternalFrost</Terrain>
    <SpawnProb>0.08</SpawnProb>
    <PerRealmMax>1</PerRealmMax>
    <Labels>ENEMY,MINION</Labels>
  </Object>
</Objects>
<!-- Last modified by raymond at 7:52 PM EST December 23rd, 2026 -->
