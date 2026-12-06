<?xml version="1.0" encoding="utf-8"?>
<Objects>
  <Object id="Ship Graveyard Spawner" type="0x563E">
    <Class>Character</Class>
    <Enemy />
    <Invincible />
    <Texture>
      <File>invisible</File>
      <Index>0</Index>
    </Texture>
    <Size>0</Size>
    <NoMiniMap />
  </Object>
  <Object id="Shipwreck Sunken Treasure" type="0x86d7">
    <DisplayId>Sunken Treasure</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>63</Index>
    </AnimatedTexture>
    <Color>0xD50065</Color>
    <MinimapIcon piece="Miniboss" />
    <HitSound>monster/djinn_hit</HitSound>
    <DeathSound>monster/wooden_walls_death</DeathSound>
    <CustomHitbox x="0" y="0" scale="2.0" />
    <Size>130</Size>
    <MaxHitPoints>25000</MaxHitPoints>
    <Defense>35</Defense>
    <Quest />
    <Hero />
    <Exp>6000</Exp>
    <BXP>30000</BXP>
    <RealmScore biome="DeepSea">750</RealmScore>
    <TrackLoot />
    <Level>20</Level>
    <Projectile id="0">
      <ObjectId>Bilgewater Coin Gold</ObjectId>
      <Speed>58</Speed>
      <Damage>140</Damage>
      <LifetimeMS>2000</LifetimeMS>
      <Size>110</Size>
      <Amplitude>1</Amplitude>
      <Frequency>1.2</Frequency>
      <MultiHit />
      <ConditionEffect duration="3">Exposed</ConditionEffect>
    </Projectile>
  </Object>
  <!--@exalt Object id="Jewel Angler" type="0x86d8" from="heroes" sha="d260e4e0" -->
</Objects>
<!-- Last modified by raymond at 12:52 AM EST December 6th, 2026 -->
