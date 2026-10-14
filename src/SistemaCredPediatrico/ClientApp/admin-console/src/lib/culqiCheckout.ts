declare global {
  interface Window {
    Culqi?: CulqiGlobal;
    culqi?: () => void;
  }
}

type CulqiGlobal = {
  publicKey: string;
  settings: (opts: Record<string, unknown>) => void;
  options: (opts: Record<string, unknown>) => void;
  open: () => void;
  close: () => void;
  token?: { id: string; email?: string };
  order?: { id: string };
  error?: { user_message?: string; merchant_message?: string };
};

let scriptPromise: Promise<void> | null = null;

export function loadCulqiScript(): Promise<void> {
  if (window.Culqi) return Promise.resolve();
  if (scriptPromise) return scriptPromise;
  scriptPromise = new Promise((resolve, reject) => {
    const s = document.createElement('script');
    s.src = 'https://checkout.culqi.com/js/v4';
    s.async = true;
    s.onload = () => resolve();
    s.onerror = () => reject(new Error('No se pudo cargar Culqi Checkout.'));
    document.body.appendChild(s);
  });
  return scriptPromise;
}

export type CulqiCheckoutConfig = {
  publicKey: string;
  title: string;
  amountCentimos: number;
  orderId?: string | null;
  email?: string | null;
  paymentMethods?: {
    tarjeta?: boolean;
    yape?: boolean;
    bancaMovil?: boolean;
    agente?: boolean;
    billetera?: boolean;
    cuotealo?: boolean;
  };
};

export async function abrirCulqiCheckout(
  config: CulqiCheckoutConfig,
  onToken: (tokenId: string, email?: string) => Promise<void>,
  onOrder: (orderId: string) => Promise<void>
): Promise<void> {
  await loadCulqiScript();
  const Culqi = window.Culqi;
  if (!Culqi) throw new Error('Culqi no disponible.');

  Culqi.publicKey = config.publicKey;

  const settings: Record<string, unknown> = {
    title: config.title,
    currency: 'PEN',
    amount: config.amountCentimos
  };
  if (config.orderId) settings.order = config.orderId;
  Culqi.settings(settings);

  const pm = config.paymentMethods ?? {};
  Culqi.options({
    lang: 'es',
    installments: false,
    paymentMethods: {
      tarjeta: pm.tarjeta ?? true,
      yape: pm.yape ?? true,
      bancaMovil: pm.bancaMovil ?? !!config.orderId,
      agente: pm.agente ?? !!config.orderId,
      billetera: pm.billetera ?? !!config.orderId,
      cuotealo: pm.cuotealo ?? false
    },
    style: {
      buttonText: 'Pagar licencia',
      bannerColor: '#059669',
      buttonBackground: '#059669'
    }
  });

  window.culqi = async () => {
    try {
      if (Culqi.token?.id) {
        Culqi.close();
        await onToken(Culqi.token.id, Culqi.token.email ?? config.email ?? undefined);
      } else if (Culqi.order?.id) {
        Culqi.close();
        await onOrder(Culqi.order.id);
      } else if (Culqi.error) {
        throw new Error(Culqi.error.user_message ?? Culqi.error.merchant_message ?? 'Pago cancelado.');
      }
    } catch (e) {
      console.error(e);
    }
  };

  Culqi.open();
}
