import { Observable } from 'rxjs';
import { CoinsApi } from '../../core/api/coins-api';
import { CoinBoard, CoinList, LaunchStage } from '../../core/models';

export type BoardKey = CoinList | LaunchStage;

export interface Board {
  label: string;
  explains: string;
  showsProgress?: boolean;
  load: (api: CoinsApi) => Observable<CoinBoard>;
}

const trending = (list: CoinList, label: string, period: string): Board => ({
  label,
  explains: `The coins with the most going on in the last ${period}, in GMGN's order.`,
  load: (api) => api.board(list),
});

/** Every list on the Coins page. A new list is one entry here. */
export const BOARDS: Readonly<Record<BoardKey, Board>> = {
  '5m': trending('5m', '5 min', '5 minutes'),
  '1h': trending('1h', '1 h', 'hour'),
  '6h': trending('6h', '6 h', '6 hours'),
  '24h': trending('24h', '24 h', '24 hours'),
  searched: {
    label: 'Most searched',
    explains: 'What people look up on GMGN right now. Attention often comes before volume.',
    load: (api) => api.board('searched'),
  },
  new: {
    label: 'New',
    explains: 'Launched moments ago. Most of these go to zero, so look at who launched them.',
    showsProgress: true,
    load: (api) => api.launches('new'),
  },
  graduating: {
    label: 'Almost graduated',
    explains: 'Their launch curve is nearly full. At 100% they move to an open market.',
    showsProgress: true,
    load: (api) => api.launches('graduating'),
  },
  graduated: {
    label: 'Graduated',
    explains: 'Just moved from the launch curve to an open market.',
    load: (api) => api.launches('graduated'),
  },
};

export const BOARD_GROUPS: readonly { label: string; keys: readonly BoardKey[] }[] = [
  { label: 'Trending', keys: ['5m', '1h', '6h', '24h', 'searched'] },
  { label: 'Launches', keys: ['new', 'graduating', 'graduated'] },
];
