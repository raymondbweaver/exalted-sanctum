<Objects>
  <Object type="0x1839" id="Gothic Bookshelf Destructible">
    <Class>Wall</Class>
    <RandomTexture>
      <Texture>
        <File>exaltLofiEnvironment3</File><Index>0xb4</Index>
      </Texture>
      <Texture>
        <File>exaltLofiEnvironment3</File><Index>0xb5</Index>
      </Texture>
    </RandomTexture>
    <Top>
      <Texture>
        <File>exaltLofiEnvironment3</File><Index>0xb6</Index>
      </Texture>
    </Top>
    <HitSound>monster/stone_walls_hit</HitSound>
    <DeathSound>monster/stone_walls_death</DeathSound>
    <MaxHitPoints>3000</MaxHitPoints>
    <Static />
    <FullOccupy />
    <OccupySquare />
    <EnemyOccupySquare />
    <Enemy />
    <Exp>0</Exp>
    <BlocksSight />
    <KillStat stat="StructureKills" />
    <Labels>ENEMY,MINION,NOMISSIONKILLCOUNT</Labels>
  </Object>
  <Object type="0x0bcf" id="Coffin Deux">
    <Enemy />
    <Class>Character</Class>
    <Texture>
      <File>exaltLofiObjBig</File><Index>0x22</Index>
    </Texture>
    <HitSound>monster/wooden_walls_hit</HitSound>
    <DeathSound>monster/stone_walls_death</DeathSound>
    <MaxHitPoints>20000</MaxHitPoints>
    <Defense>25</Defense>
    <Exp>500</Exp>
    <Size>120</Size>
    <ShadowSize>80</ShadowSize>
    <TrackLoot />
    <StasisImmune />
    <Labels>ENEMY,MINION,TRACKLOOT,MINION_STRONG</Labels>
  </Object>
  <Object type="0x1724" id="Vampire Bat Swarmer Boss">
    <DisplayId>Vampire Bat Swarmer</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>chars8x8rEncounters</File><Index>26</Index>
    </AnimatedTexture>
    <HitSound>monster/bats_hit</HitSound>
    <DeathSound>monster/bats_death</DeathSound>
    <MaxHitPoints>200</MaxHitPoints>
    <Defense>25</Defense>
    <Exp>0</Exp>
    <Z>0.24</Z>
    <Flying />
    <Size>80</Size>
    <ShadowSize>80</ShadowSize>
    <Projectile id="0">
      <ObjectId>Invisible</ObjectId>
      <Damage>20</Damage>
      <Speed>0</Speed>
      <Size>80</Size>
      <LifetimeMS>100</LifetimeMS>
      <ArmorPiercing />
      <ConditionEffect duration="3.6">Unstable</ConditionEffect>
    </Projectile>
  </Object>
  <Object type="0x1721" id="Vampire Bat Swarmer Ruthven">
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>chars8x8rEncounters</File><Index>26</Index>
    </AnimatedTexture>
    <HitSound>monster/bats_hit</HitSound>
    <DeathSound>monster/bats_death</DeathSound>
    <MaxHitPoints>200</MaxHitPoints>
    <Defense>25</Defense>
    <Exp>0</Exp>
    <Z>0.24</Z>
    <Flying />
    <Size>80</Size>
    <ShadowSize>80</ShadowSize>
    <Projectile id="0">
      <ObjectId>Invisible</ObjectId>
      <Damage>20</Damage>
      <Speed>0</Speed>
      <Size>80</Size>
      <LifetimeMS>100</LifetimeMS>
      <ArmorPiercing />
      <ConditionEffect duration="3.6">Unstable</ConditionEffect>
    </Projectile>
    <KillStat stat="CritterKills" />
    <Labels>ENEMY,MINION,CRITTER,MINION_WEAK</Labels>
  </Object>
  <Object type="0x1723" id="Bat Swarm Master">
    <Class>GameObject</Class>
    <AnimatedTexture>
      <File>chars8x8rEncounters</File><Index>26</Index>
    </AnimatedTexture>
    <Size>30</Size>
  </Object>
  <Object type="0x1725" id="Ruthven 50P Helper">
    <Class>GameObject</Class>
    <Texture>
      <File>exaltLofiObjBig</File><Index>0x22</Index>
    </Texture>
    <Size>0</Size>
  </Object>
  <Object type="0x1726" id="Lord Ruthven Anchor">
    <Class>GameObject</Class>
    <Texture>
      <File>invisible</File><Index>0</Index>
    </Texture>
    <Size>0</Size>
  </Object>
</Objects>
<!-- Last modified by raymond at 12:52 AM EST December 6th, 2026 -->
