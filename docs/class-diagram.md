# Class diagram

The classes that carry the decisions in each service. Controllers, options and data records are left out. For how the services fit together, see [architecture](architecture.md).

## Discovery: find tokens, record the market

```mermaid
classDiagram
    direction LR
    class ITokenSource {
        <<interface>>
    }
    class IMarketData {
        <<interface>>
    }
    class ITokenStore {
        <<interface>>
    }
    ITokenSource <|.. LatestProfilesSource
    ITokenSource <|.. TrendingMetasSource
    ITokenSource <|.. BusiestTokensSource
    IMarketData <|.. DexScreenerMarketData
    ITokenStore <|.. TokenStore
    DiscoverTokens ..> ITokenSource : gets candidates
    DiscoverTokens --> MarketReader
    RefreshMarkets --> MarketReader
    MarketReader --> IMarketData
    DiscoverTokens --> ITokenStore
    RefreshMarkets --> ITokenStore
    ITokenStore ..> Token
```

A new place to find tokens is a new `ITokenSource`. Nothing else changes.

## Themes: sort tokens

```mermaid
classDiagram
    direction LR
    class IThemeClassifier {
        <<interface>>
    }
    class ICopilotChat {
        <<interface>>
    }
    class IChangePublisher {
        <<interface>>
    }
    IThemeClassifier <|.. SourceHintClassifier
    IThemeClassifier <|.. KeywordClassifier
    ICopilotChat <|.. CopilotSdkChat
    IChangePublisher <|.. ChangePublisher
    TokenObserver --> ThemeSorter
    ThemeEditor --> ThemeSorter
    ThemeSorter --> "in order" IThemeClassifier
    CopilotSortingJob --> CopilotThemeClassifier
    CopilotSortingJob ..> CopilotBatches
    CopilotThemeClassifier --> ICopilotChat
    CopilotBatches --> IChangePublisher
    TokenAssignment --> Theme : theme slug
```

## Trust: spot faked volume

```mermaid
classDiagram
    direction LR
    class IVolumeFlag {
        <<interface>>
        Check(evidence) Flag?
    }
    class IEvidenceSource {
        <<interface>>
    }
    IVolumeFlag <|.. RepeatTradersFlag
    IVolumeFlag <|.. ThinLiquidityFlag
    IVolumeFlag <|.. EmptyPoolFlag
    IVolumeFlag <|.. FlatPriceFlag
    IVolumeFlag <|.. BalancedTradesFlag
    IVolumeFlag <|.. LinkedInsidersFlag
    IVolumeFlag <|.. WashTradingFlag
    TrustAssessor --> "many" IVolumeFlag
    TrustAssessor --> SuspicionPolicy
    TrustScoring --> TrustAssessor
    TrustScoring ..> TokenTrust
    IEvidenceSource <|.. GeckoTerminalSource
    IEvidenceSource <|.. RugCheckSource
    DeepCheckCycle --> SourceRunner
    SourceRunner ..> IEvidenceSource
    DeepCheckCycle ..> DeepCheckSelection : who deserves a check
```

A new clue is a new `IVolumeFlag`.

## Radar: turn it all into stages (CQRS)

```mermaid
classDiagram
    direction LR
    class IStageRule {
        <<interface>>
    }
    class IBaselineStrategy {
        <<interface>>
    }
    class IRadarRecords {
        <<interface>>
    }
    IStageRule <|.. QuietRule
    IStageRule <|.. OneCoinRule
    IStageRule <|.. HeatingRule
    IStageRule <|.. EarlyRule
    IStageRule <|.. FadingRule
    IStageRule <|.. SteadyRule
    StageClassifier --> "first match wins" IStageRule
    IBaselineStrategy <|.. RecordedHistoryBaseline
    IBaselineStrategy <|.. TokenDayBaseline

    namespace Commands {
        class ApplyTokenChangesHandler
        class TakeSnapshotHandler
        class GradeSignalsHandler
        class PruneHistoryHandler
    }
    namespace Queries {
        class RadarQuery
        class ThemeDetailQuery
        class TimelineQuery
        class ReportCardQuery
        class SignalsQuery
    }
    TakeSnapshotHandler ..> ThemeCalculator
    TakeSnapshotHandler ..> StageClassifier
    TakeSnapshotHandler ..> ThemeSnapshot : writes
    TakeSnapshotHandler ..> Signal : raises
    GradeSignalsHandler ..> SignalOutcome : writes
    RadarQuery --> IRadarRecords : read only
    ThemeDetailQuery --> IRadarRecords
    TimelineQuery --> IRadarRecords
    ReportCardQuery --> IRadarRecords
    SignalsQuery --> IRadarRecords
    IRadarRecords <|.. RadarRecords
```

## Flow: follow the money

```mermaid
classDiagram
    direction LR
    class IFeed {
        <<interface>>
        RunAsync() found
    }
    class IFlowRule {
        <<interface>>
    }
    class ICoinCheck {
        <<interface>>
    }
    class ITraderCheck {
        <<interface>>
    }
    class IGmgnConnection {
        <<interface>>
    }
    FeedRunner --> IFeed : each at its own pace
    IFeed <|.. TapeFeed
    IFeed <|.. FastTrendingFeed
    IFeed <|.. LaunchFeed
    IFeed <|.. TraderStatsFeed
    IFeed <|.. SpotlightFeed
    IFeed <|.. GradeFeed
    IFlowRule <|.. ExitRule
    IFlowRule <|.. SplitRule
    IFlowRule <|.. HypeRule
    IFlowRule <|.. ClusterRule
    ICoinCheck <|.. LiquidityCheck
    ICoinCheck <|.. CreatorRecordCheck
    ICoinCheck <|.. WashTradingCheck
    CoinInspector --> "all" ICoinCheck
    ITraderCheck <|.. EdgeCheck
    ITraderCheck <|.. PaceCheck
    ITraderCheck <|.. LossCheck
    TapeFeed ..> ITradeSource
    ITradeSource <|.. GmgnTape
    GmgnTape --> IGmgnConnection
    ICoinSource <|.. CachedCoins
    CachedCoins --> GmgnCoins : asks once
    GmgnCoins --> IGmgnConnection
```

Not every feed and check is drawn. Each kind of GMGN data has its own small interface, such as `ITradeSource` or `ICandleSource`, so another provider can replace one part. A new warning is a new `ICoinCheck`.

## Assistant and Gateway

```mermaid
classDiagram
    direction LR
    class ITideWatchApi {
        <<interface>>
    }
    ITideWatchApi <|.. GatewayApi
    RadarTools --> ITideWatchApi
    TokenTools --> ITideWatchApi
    FlowTools --> ITideWatchApi
    CoinTools --> ITideWatchApi
    TraderTools --> ITideWatchApi
    RadarTools ..> RadarComparison
```

The gateway is configuration (YARP routes) plus `SecurityHeadersMiddleware`.
