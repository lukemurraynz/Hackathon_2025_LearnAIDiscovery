import React from 'react';
import { Card, CardHeader, Badge, Text } from '@fluentui/react-components';

export interface ContentSourceItem {
  title: string;
  url: string;
  type?: string; // video | community | documentation | code
  platform?: string; // YouTube, Blog, GitHub, etc.
  description?: string;
}

interface Props {
  title?: string;
  items: ContentSourceItem[];
}

const ContentSourcesCard: React.FC<Props> = ({ title = 'Content from MVP Social Links', items }) => {
  if (!items || items.length === 0) return null;

  return (
    <Card style={{ marginBottom: '16px', padding: '16px' }} aria-label={title}>
      <CardHeader
        header={<Text weight="semibold">{title}</Text>}
        description={<Text size={300}>Latest items discovered from the author profile links.</Text>}
      />
      <div style={{ display: 'grid', gap: 12 }}>
        {items.map((it, idx) => (
          <div key={idx} style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
            <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
              <a href={it.url} target="_blank" rel="noopener noreferrer" style={{ fontWeight: 600 }}>
                {it.title || it.url}
              </a>
              {it.type && <Badge appearance="outline">{it.type}</Badge>}
              {it.platform && <Badge appearance="outline">{it.platform.replace('|Upgraded', '')}</Badge>}
              {typeof it.platform === 'string' && it.platform.includes('|Upgraded') && (
                <Badge appearance="tint" color="brand">Likely (Upgraded)</Badge>
              )}
            </div>
            {it.description && (
              <Text size={300} style={{ color: '#605e5c' }}>{it.description}</Text>
            )}
          </div>
        ))}
      </div>
    </Card>
  );
};

export default ContentSourcesCard;
