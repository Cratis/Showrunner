---
title: React components
description: Show the environments a control plane operates, enroll and revoke them and restart their workloads with themable React components.
---

`@cratis/showrunner.controlroom.react` is the user interface of the control plane: the environments, with whether each is connected, its version and when it was last heard from; the workloads of the selected one with a restart for each; and dialogs to enroll and to revoke.

## Slot it into an application

```shell
yarn add @cratis/showrunner.controlroom.react @cratis/showrunner.controlroom @cratis/arc @cratis/arc.react @cratis/components @cratis/fundamentals
```

Import the stylesheet once, after the Cratis Components stylesheets:

```css
@import '@cratis/components/tokens';
@import '@cratis/components/styles';
@import '@cratis/components/theme';
@import '@cratis/showrunner.controlroom.react/styles';
```

Render the screen inside `<Arc>`, the dialog registration and a `CratisComponentsProvider` with a toaster:

```tsx
import { ControlRoomEnvironments, ControlRoomProvider } from '@cratis/showrunner.controlroom.react';

export const Environments = () => (
    <ControlRoomProvider locale='en'>
        <ControlRoomEnvironments />
    </ControlRoomProvider>
);
```

The person must pass the control plane's authorization policy, or the list says they may not operate.

## Theme and translate

Every color comes from the `--cratis-*` tokens, so the Cratis Components theme and dark mode apply. Every text is a label: pass `labels` to `ControlRoomProvider` to replace any of them, by section; the rest stay English. A text with `{name}` has the value put in.

```tsx
<ControlRoomProvider labels={{ environments: { title: 'Miljøer' }, common: { cancel: 'Avbryt' } }} locale='nb'>
```

## What is exported

| Export | What it is |
| --- | --- |
| `ControlRoomEnvironments` | The environments screen, with the enroll button and the details of the selected environment |
| `EnvironmentDetails`, `WorkloadsPanel` | The details and the workloads, for a host that lays the screen out itself |
| `EnrollEnvironmentDialog`, `EnrollmentBundleDialog`, `RevokeEnvironmentDialog`, `RestartWorkloadDialog` | The dialogs, opened with `useDialog` |
| `ControlRoomProvider`, `useControlRoomLabels` | Texts and language |
| `statusOf`, `badgeFor` | How an environment is worded and coloured |
