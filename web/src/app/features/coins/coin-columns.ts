import { CoinCard, CoinVerdict } from '../../core/models';
import { Columns, moment } from '../../shared/sort/sorting';

const SAFEST_FIRST: Record<CoinVerdict, number> = { Clean: 3, Careful: 2, Unknown: 1, Risky: 0 };

export const safety = (verdict: CoinVerdict): number => SAFEST_FIRST[verdict];

export const COIN_COLUMNS = {
  name: (card) => card.coin.symbol,
  theme: (card) => card.theme?.name,
  safety: (card) => safety(card.inspection.verdict),
  price: (card) => card.coin.priceUsd,
  change5m: (card) => card.coin.change5m,
  change1h: (card) => card.coin.change1h,
  volume: (card) => card.coin.volumeUsd,
  liquidity: (card) => card.coin.liquidityUsd,
  marketCap: (card) => card.coin.marketCapUsd,
  holders: (card) => card.coin.holders,
  smart: (card) => card.coin.smartWallets,
  kol: (card) => card.coin.kolWallets,
  net: (card) => card.flow?.flow.netUsd,
  progress: (card) => card.coin.progress,
  // The oldest coin has the highest age.
  age: (card) => (card.coin.createdAt ? -moment(card.coin.createdAt)! : null),
} satisfies Columns<CoinCard>;
