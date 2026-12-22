# @cratis/showrunner.controlroom.react

React components for the Showrunner control room: the environments a control plane operates, their enrollment, liveness and restart. They are built on
`@cratis/arc.react` and `@cratis/components`, take their colors from the `--cratis-*` tokens, and need the generated proxies in `@cratis/showrunner.controlroom`.

```tsx
import { ControlRoomEnvironments, ControlRoomProvider } from '@cratis/showrunner.controlroom.react';

export const Environments = () => (
    <ControlRoomProvider>
        <ControlRoomEnvironments />
    </ControlRoomProvider>
);
```

See the [control room documentation](https://github.com/Cratis/Showrunner/blob/main/Documentation/ControlRoom/index.md).
