import type { LucideIcon } from "lucide-react";
import {
  ArrowLeftRightIcon,
  BellIcon,
  ChartNoAxesCombinedIcon,
  CoinsIcon,
  FolderIcon,
  HandCoinsIcon,
  HandshakeIcon,
  LanguagesIcon,
  LayoutDashboardIcon,
  LightbulbIcon,
  LuggageIcon,
  MailIcon,
  MapIcon,
  MapPinIcon,
  MessageCircleIcon,
  SettingsIcon,
  ShieldCheckIcon,
  SlidersHorizontalIcon,
  TagIcon,
  TagsIcon,
  TicketIcon,
  TriangleAlertIcon,
  TruckIcon,
  UserRoundIcon,
  UserShieldIcon,
  WalletIcon,
} from "lucide-react";

export type NavSubItem = {
  title: string;
  url: string;
  icon?: LucideIcon;
  comingSoon?: boolean;
  newTab?: boolean;
  permissions?: string[];
  hideInSidebar?: boolean;
};

export type NavMainItem = {
  title: string;
  url: string;
  icon?: LucideIcon;
  subItems?: NavSubItem[];
  comingSoon?: boolean;
  newTab?: boolean;
  permissions?: string[];
  hideInSidebar?: boolean;
};

export type NavGroup = {
  id: number;
  label?: string;
  items: NavMainItem[];
  separator?: boolean;
  separatorLabel?: string;
};

export const navigationRoutes: NavGroup[] = [
  {
    id: 1,
    label: "Plataforma",
    items: [
      {
        title: "Inicio",
        url: "/",
        icon: LayoutDashboardIcon,
      },
      {
        title: "Dashboard",
        url: "/dashboard",
        icon: ChartNoAxesCombinedIcon,
        permissions: ["Booking:ViewResource", "*:*"],
      },
      {
        title: "Accesos",
        url: "/users",
        icon: UserShieldIcon,
        permissions: [
          "Account:ViewResource",
          "Accounts:Read",
          "Role:ViewResource",
          "Roles:Read",
          "*:*",
        ],
        subItems: [
          {
            title: "Roles y permisos",
            url: "/users/roles",
            icon: ShieldCheckIcon,
            permissions: ["Role:ViewResource", "Roles:Read", "*:*"],
          },
        ],
      },
      {
        title: "Tipos de Cambio",
        url: "/exchange-rates",
        icon: ArrowLeftRightIcon,
        permissions: [
          "ExchangeRate:ViewResource",
          "Currency:ViewResource",
          "*:*",
        ],
        subItems: [
          {
            title: "Monedas",
            url: "/exchange-rates/currencies",
            icon: CoinsIcon,
            permissions: ["Currency:ViewResource", "*:*"],
          },
        ],
      },
      {
        title: "Idiomas",
        url: "/languages",
        icon: LanguagesIcon,
        permissions: ["Language:ViewResource", "*:*"],
      },
      {
        title: "Tours",
        url: "/tours",
        icon: MapIcon,
        permissions: [
          "Tour:ViewResource",
          "TourCategory:ViewResource",
          "Destination:ViewResource",
          "Tag:ViewResource",
          "*:*",
        ],
        subItems: [
          {
            title: "Categorías",
            url: "/tours/labels/categories",
            icon: FolderIcon,
            permissions: ["TourCategory:ViewResource", "*:*"],
          },
          {
            title: "Destinos",
            url: "/tours/labels/destinations",
            icon: MapPinIcon,
            permissions: ["Destination:ViewResource", "*:*"],
          },
          {
            title: "Palabras clave",
            url: "/tours/labels/tags",
            icon: TagIcon,
            permissions: ["Tag:ViewResource", "*:*"],
          },
        ],
      },
      {
        title: "Ejes de variación",
        url: "/variant-attributes",
        icon: SlidersHorizontalIcon,
        permissions: ["VariantAttribute:ViewResource", "*:*"],
      },
      {
        title: "Servicios",
        url: "/services",
        icon: TicketIcon,
        permissions: ["Service:ViewResource", "*:*"],
      },
      {
        title: "Recomendaciones",
        url: "/recommendations",
        icon: LightbulbIcon,
        permissions: ["Recommendation:ViewResource", "*:*"],
      },
      {
        title: "Proveedores",
        url: "/suppliers",
        icon: TruckIcon,
        permissions: [
          "Supplier:ViewResource",
          "SupplierCategory:ViewResource",
          "*:*",
        ],
        subItems: [
          {
            title: "Categorías",
            url: "/suppliers/categories",
            icon: TagsIcon,
            permissions: ["SupplierCategory:ViewResource", "*:*"],
          },
        ],
      },
      {
        title: "Clientes",
        url: "/customers",
        icon: HandshakeIcon,
        permissions: ["Customer:ViewResource", "*:*"],
      },
      {
        title: "Asesores",
        url: "/sellers",
        icon: UserRoundIcon,
        permissions: ["Seller:ViewResource", "*:*"],
      },
      {
        title: "Reservas",
        url: "/bookings",
        icon: LuggageIcon,
        permissions: ["Booking:ViewResource", "*:*"],
      },
      {
        title: "Incidencias",
        url: "/incidents",
        icon: TriangleAlertIcon,
        permissions: ["Incident:ViewResource", "*:*"],
      },
      {
        title: "Cuentas por Cobrar",
        url: "/billing",
        icon: WalletIcon,
        permissions: [
          "Payment:ViewResource",
          "PaymentHolder:ViewResource",
          "*:*",
        ],
      },
      {
        title: "Cuentas por Pagar",
        url: "/payables",
        icon: HandCoinsIcon,
        permissions: ["SupplierPayment:ViewResource", "*:*"],
      },
      {
        title: "Preferencias",
        url: "/account/preferences",
        icon: SettingsIcon,
      },
      {
        title: "Notificaciones",
        url: "/notifications",
        icon: BellIcon,
      },
      {
        title: "Envíos de Correo",
        url: "/email-deliveries",
        icon: MailIcon,
        permissions: ["EmailDelivery:ViewResource", "*:*"],
      },
      {
        title: "Correspondencia",
        url: "/correspondence",
        icon: MessageCircleIcon,
        permissions: ["Mailbox:ManageOwn", "*:*"],
      },
    ],
  },
];
