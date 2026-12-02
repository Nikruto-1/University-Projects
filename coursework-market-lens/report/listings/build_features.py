def build_features(frame):
    parts = []
    for symbol, g in frame.groupby('symbol', sort=True):
        g = g.sort_values('date').copy()
        c = g.close
        r = c.pct_change(fill_method=None)
        for n in [1, 5, 10, 20]:
            g[f'return_{n}'] = c.pct_change(n, fill_method=None)
        for n in [5, 20]:
            g[f'volatility_{n}'] = (
                r.rolling(n, min_periods=n).std(ddof=1)
            )
            g[f'ma_gap_{n}'] = (
                c / c.rolling(n, min_periods=n).mean() - 1
            )
        g['intraday_return'] = c / g.open - 1
        g['daily_range'] = (g.high - g.low) / c
        g['volume_ratio_20'] = (
            g.volume / g.volume.rolling(20, min_periods=20).mean() - 1
        )
        g['target_date'] = g.date.shift(-1)
        g['next_return'] = c.shift(-1) / c - 1
        g['target'] = (g.next_return > 0).astype('int8')
        g.loc[g.next_return.isna(), 'target'] = -1
        parts.append(g)
    return (
        pd.concat(parts, ignore_index=True)
        .replace([np.inf, -np.inf], np.nan)
        .dropna(subset=FEATURES)
        .sort_values(['date', 'symbol'])
        .reset_index(drop=True)
    )
